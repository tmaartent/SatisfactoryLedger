using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals.Tests.Results;

/// <summary>
/// What CI checks without a model (ADR-0035): the committed runs and the baseline are valid, the newest run reaches the
/// baseline on every check, and it was made with the current prompt. Fixed results files, written to a folder of their own.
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

    /// <summary>A run in which each case's answers pass the checks named.</summary>
    private static EvalRun Run(DateTimeOffset startedAt, string fingerprint = Prompt, IEnumerable<string>? cases = null, params string[] failing)
    {
        List<CaseResult> results =
        [
            .. (cases ?? CaseNames).Select(name => new CaseResult(name, "A story.", JsonDocument.Parse("{}").RootElement, [.. Enumerable.Range(1, 3).Select(repeat =>
                new AnswerResult(repeat, "An answer.", [1200], ExplanationChecks.All.ToDictionary(check => check, check => !failing.Contains(check), StringComparer.Ordinal), new Dictionary<string, string>()))])),
        ];
        return new EvalRun(EvalResults.ExplainAFinding, startedAt, "qwen2.5:7b", fingerprint, 3, results, EvalRun.RatesOf(results, ExplanationChecks.All));
    }

    private static Baseline BaselineOf(EvalRun run) => new("the first run", run.PassRates);

    private GuardrailReport Check() => EvalGuardrails.Check(_results, Prompt, CaseNames);

    [Fact]
    public void With_no_run_committed_yet_the_guardrails_pass_and_say_so()
    {
        GuardrailReport report = Check();

        Assert.Empty(report.Problems);
        Assert.Contains("No eval run is committed yet", report.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void A_run_at_the_baseline_made_with_the_current_prompt_passes()
    {
        EvalRun run = Run(Monday, failing: ExplanationChecks.Cause);
        _results.Write(run);
        _results.WriteBaseline(BaselineOf(run));

        Assert.Empty(Check().Problems);
    }

    [Fact]
    public void A_check_below_its_baseline_fails()
    {
        _results.WriteBaseline(BaselineOf(Run(Monday)));
        _results.Write(Run(Monday.AddDays(1), failing: ExplanationChecks.Names));

        Assert.Contains(Check().Problems, problem => problem.Contains("names", StringComparison.Ordinal) && problem.Contains("baseline", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_newest_run_is_held_to_the_baseline()
    {
        _results.Write(Run(Monday, failing: ExplanationChecks.Names));
        EvalRun newest = Run(Monday.AddDays(1));
        _results.Write(newest);
        _results.WriteBaseline(BaselineOf(newest));

        Assert.Empty(Check().Problems);
    }

    [Fact]
    public void A_newest_run_made_with_another_prompt_fails_so_a_prompt_change_is_not_merged_unevaluated()
    {
        EvalRun run = Run(Monday, fingerprint: "an-older-prompt");
        _results.Write(run);
        _results.WriteBaseline(BaselineOf(run));

        Assert.Contains(Check().Problems, problem => problem.Contains("prompt", StringComparison.Ordinal));
    }

    [Fact]
    public void A_run_without_a_baseline_fails()
    {
        _results.Write(Run(Monday));

        Assert.Contains(Check().Problems, problem => problem.Contains("baseline", StringComparison.Ordinal));
    }

    [Fact]
    public void A_newest_run_without_every_case_fails()
    {
        EvalRun run = Run(Monday, cases: [CaseNames[0]]);
        _results.Write(run);
        _results.WriteBaseline(BaselineOf(run));

        Assert.Contains(Check().Problems, problem => problem.Contains("bottleneck", StringComparison.Ordinal));
    }

    [Fact]
    public void Pass_rates_that_do_not_follow_from_the_answers_are_not_valid()
    {
        EvalRun honest = Run(Monday, failing: ExplanationChecks.Numbers);
        EvalRun run = honest with { PassRates = Run(Monday).PassRates };
        _results.Write(run);
        _results.WriteBaseline(BaselineOf(run));

        Assert.Contains(Check().Problems, problem => problem.Contains("numbers", StringComparison.Ordinal) && problem.Contains("answers", StringComparison.Ordinal));
    }

    [Fact]
    public void A_run_with_fewer_answers_than_its_repeats_is_not_valid()
    {
        EvalRun run = Run(Monday) with { Repeats = 4 };
        _results.Write(run);
        _results.WriteBaseline(BaselineOf(run));

        Assert.Contains(Check().Problems, problem => problem.Contains("repeats", StringComparison.Ordinal));
    }

    /// <summary>The guardrails over the runs and the baseline committed in evals/, with the current prompt and cases.</summary>
    [Fact]
    public void The_committed_results_hold_for_the_current_prompt_and_cases()
    {
        GuardrailReport report = EvalGuardrails.Check(
            EvalResults.Committed(EvalResults.ExplainAFinding), ExplanationPrompt.Fingerprint, [.. EvalCases.All.Select(evalCase => evalCase.Name)]);

        TestContext.Current.SendDiagnosticMessage(report.Summary);
        Assert.True(report.Problems.Count == 0, string.Join(Environment.NewLine, report.Problems));
    }
}
