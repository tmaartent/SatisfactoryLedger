using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

/// <summary>
/// What CI checks without a model (ADR-0035): the committed runs and the baseline are valid, the newest run reaches the
/// baseline on every check, and it was made with what the model reads now. Fixed results files, in a folder of their own.
/// </summary>
public sealed class EvalGuardrailsTests : IDisposable
{
    private const string Prompt = "the-current-prompt";
    private static readonly string[] CaseNames = ["too few producers", "bottleneck"];
    private static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private readonly EvalResults _results = new(Path.Combine(Path.GetTempPath(), "eval-guardrails", Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
        if (Directory.Exists(_results.Folder))
        {
            Directory.Delete(_results.Folder, recursive: true);
        }
    }

    private static AnswerResult Answer(int repeat, params Check[] failing) =>
        new(repeat, "An answer.", [1200], ExplanationChecks.All.ToDictionary(check => check, check => !failing.Contains(check)), new Dictionary<Check, string>());

    private static CaseResult Case(string name, params Check[] failing) =>
        CaseResult.Of(name, "A story.", JsonDocument.Parse("{}").RootElement, [.. Enumerable.Range(1, 3).Select(repeat => Answer(repeat, failing))]);

    /// <summary>A run in which each case's answers pass every check but those named.</summary>
    private static EvalRun Run(DateTimeOffset startedAt, string fingerprint = Prompt, IEnumerable<string>? cases = null, params Check[] failing) =>
        EvalRun.Of(startedAt, "qwen2.5:7b", fingerprint, 3, [.. (cases ?? CaseNames).Select(name => Case(name, failing))]);

    private static Baseline BaselineOf(EvalRun run) => new("the first run", run.PassRates);

    private GuardrailReport Guard() => EvalGuardrails.Check(_results, Prompt, CaseNames);

    private void Commit(EvalRun run, Baseline? baseline = null)
    {
        _results.Write(run);
        _results.WriteBaseline(baseline ?? BaselineOf(run));
    }

    [Fact]
    public void With_no_run_committed_yet_the_guardrails_pass_and_say_so()
    {
        GuardrailReport report = Guard();

        Assert.Empty(report.Problems);
        Assert.Contains("No eval run is committed yet", report.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void A_run_at_the_baseline_made_with_the_current_prompt_passes()
    {
        Commit(Run(Monday, failing: Check.Cause));

        Assert.Empty(Guard().Problems);
    }

    [Fact]
    public void A_check_below_its_baseline_fails()
    {
        _results.WriteBaseline(BaselineOf(Run(Monday)));
        _results.Write(Run(Monday.AddDays(1), failing: Check.Names));

        Assert.Contains(Guard().Problems, problem => problem.Contains("names", StringComparison.Ordinal) && problem.Contains("baseline", StringComparison.Ordinal));
    }

    [Fact]
    public void A_check_the_baseline_leaves_out_fails()
    {
        EvalRun run = Run(Monday);
        Commit(run, new Baseline("the first run", run.PassRates.Where(rate => rate.Key != Check.Panel).ToDictionary()));

        Assert.Contains(Guard().Problems, problem => problem.Contains("panel", StringComparison.Ordinal) && problem.Contains("baseline", StringComparison.Ordinal));
    }

    [Fact]
    public void A_check_the_newest_run_leaves_out_fails()
    {
        EvalRun run = Run(Monday);
        Commit(run with { PassRates = run.PassRates.Where(rate => rate.Key != Check.Panel).ToDictionary() }, BaselineOf(run));

        Assert.Contains(Guard().Problems, problem => problem.Contains("panel", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_newest_run_is_held_to_the_baseline()
    {
        _results.Write(Run(Monday, failing: Check.Names));
        Commit(Run(Monday.AddDays(1)));

        Assert.Empty(Guard().Problems);
    }

    [Fact]
    public void A_newest_run_made_with_another_prompt_fails_so_a_prompt_change_is_not_merged_unevaluated()
    {
        Commit(Run(Monday, fingerprint: "an-older-prompt"));

        Assert.Contains(Guard().Problems, problem => problem.Contains("prompt", StringComparison.Ordinal));
    }

    [Fact]
    public void A_run_without_a_baseline_fails()
    {
        _results.Write(Run(Monday));

        Assert.Contains(Guard().Problems, problem => problem.Contains("baseline", StringComparison.Ordinal));
    }

    [Fact]
    public void A_newest_run_without_every_case_fails()
    {
        Commit(Run(Monday, cases: [CaseNames[0]]));

        Assert.Contains(Guard().Problems, problem => problem.Contains("bottleneck", StringComparison.Ordinal));
    }

    [Fact]
    public void Pass_rates_that_do_not_follow_from_the_answers_are_not_valid()
    {
        Commit(Run(Monday, failing: Check.Numbers) with { PassRates = Run(Monday).PassRates });

        Assert.Contains(Guard().Problems, problem => problem.Contains("numbers", StringComparison.Ordinal) && problem.Contains("answers", StringComparison.Ordinal));
    }

    [Fact]
    public void A_case_s_pass_rates_that_do_not_follow_from_its_answers_are_not_valid()
    {
        EvalRun run = Run(Monday);
        CaseResult honest = Case(CaseNames[0], Check.Numbers);
        Commit(run with { Cases = [honest with { PassRates = run.Cases[1].PassRates }, run.Cases[1]] }, BaselineOf(run));

        Assert.Contains(Guard().Problems, problem => problem.Contains(CaseNames[0], StringComparison.Ordinal) && problem.Contains("numbers", StringComparison.Ordinal));
    }

    [Fact]
    public void A_run_with_fewer_answers_than_its_repeats_is_not_valid()
    {
        Commit(Run(Monday) with { Repeats = 4 });

        Assert.Contains(Guard().Problems, problem => problem.Contains("repeats", StringComparison.Ordinal));
    }

    [Fact]
    public void A_case_that_passes_a_check_only_in_some_repeats_is_flaky_for_it()
    {
        CaseResult flaky = CaseResult.Of("bottleneck", "A story.", JsonDocument.Parse("{}").RootElement, [Answer(1), Answer(2, Check.Cause), Answer(3)]);

        Assert.Equal([Check.Cause], flaky.Flaky);
        Assert.Equal(0.6667, flaky.PassRates[Check.Cause]);
    }

    [Fact]
    public void The_flaky_cases_are_in_the_report()
    {
        EvalRun run = Run(Monday);
        CaseResult flaky = CaseResult.Of(CaseNames[1], "A story.", JsonDocument.Parse("{}").RootElement, [Answer(1), Answer(2, Check.Cause), Answer(3)]);
        run = EvalRun.Of(Monday, run.Model, Prompt, 3, [run.Cases[0], flaky]);
        Commit(run);

        GuardrailReport report = Guard();

        Assert.Empty(report.Problems);
        Assert.Contains("Flaky: bottleneck (cause)", report.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void A_run_reads_back_as_written_its_checks_by_name()
    {
        string file = _results.Write(Run(Monday, failing: Check.Panel));

        Assert.Contains("\"panel\": 0", File.ReadAllText(file), StringComparison.Ordinal);
        Assert.Equal(0, EvalResults.ReadRun(file).PassRates[Check.Panel]);
    }

    /// <summary>The guardrails over the runs and the baseline committed in evals/, with what the model reads now and the cases.</summary>
    [Fact]
    public async Task The_committed_results_hold_for_what_the_model_reads_now_and_the_cases()
    {
        string fingerprint = await EvalFingerprint.OfAsync(EvalCases.All, TestContext.Current.CancellationToken);

        GuardrailReport report = EvalGuardrails.Check(
            EvalResults.Committed(EvalResults.ExplainAFinding), fingerprint, [.. EvalCases.All.Select(evalCase => evalCase.Name)]);

        TestContext.Current.SendDiagnosticMessage(report.Summary);
        Assert.True(report.Problems.Count == 0, string.Join(Environment.NewLine, report.Problems));
    }
}
