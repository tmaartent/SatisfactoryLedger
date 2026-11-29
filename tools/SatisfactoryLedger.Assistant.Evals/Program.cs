using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Evals.Running;

namespace SatisfactoryLedger.Assistant.Evals;

/// <summary>
/// The eval runner (ADR-0035), run by hand: dotnet run --project tools/SatisfactoryLedger.Assistant.Evals. It starts
/// Ollama with the GPU, runs every case, writes the run, and with --baseline the baseline too. It closes with keep or
/// drop: the run against the previous committed run, on the cases whose prompt changed. With --regrade it grades a
/// committed run anew by the current checks instead, without the model.
/// </summary>
internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (RunOptions.Parse(args) is not { } options)
        {
            Console.WriteLine(RunOptions.Usage);
            return args is ["-h"] or ["--help"] ? 0 : 2;
        }

        if (options is { Baseline: true, Case: not null })
        {
            Console.WriteLine("A baseline comes from a run of every case, not of one: leave out --case.");
            return 2;
        }

        if (options.Regrade is { } regrade)
        {
            return options.Case is null ? await RegradeAsync(regrade, options.Baseline) : Refuse("A regrade is of a whole run: leave out --case.");
        }

        IReadOnlyList<EvalCase> cases = options.Case is null ? EvalCases.All : [EvalCases.Named(options.Case)];
        // A trial of one case goes to the git-ignored trials/, never among the runs the guardrail reads.
        EvalResults committed = EvalResults.Committed(EvalResults.ExplainAFinding);
        EvalResults results = options.Results is not null ? new EvalResults(options.Results) : options.Case is null ? committed : committed.Trials();
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, press) =>
        {
            press.Cancel = true;
            cancellation.Cancel();
        };

        await using OllamaContainer ollama = await OllamaContainer.StartAsync(options.Volume, cancellation.Token);
        IChatClient model = await ollama.ModelAsync(options.Model, cancellation.Token);
        EvalRun run = await EvalRunner.RunAsync(cases, model, options.Model, options.Repeats, cancellation.Token);

        // The previous committed run, read before this one may land beside it.
        string? previous = committed.RunFiles() is [.., string newest] ? newest : null;
        string file = results.Write(run);
        Console.WriteLine($"Written: {file}");
        Console.WriteLine(string.Join(Environment.NewLine, run.PassRates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Key)}: {rate.Value:P0}")));
        if (options.Baseline)
        {
            results.WriteBaseline(new Baseline(Path.GetFileName(file), run.PassRates));
            Console.WriteLine("Written as the new baseline too.");
        }

        // What CI will say of it once committed.
        Report(results, run.PromptFingerprint);
        if (previous is null)
        {
            Console.WriteLine("No previous committed run to compare with: nothing to keep or drop.");
            return 0;
        }

        // A confirm run is only judged, never written: the run above, as it is, is the one a kept change commits.
        RunComparison comparison = await RunComparison.JudgeAsync(Path.GetFileName(previous), EvalResults.ReadRun(previous), run, pooled =>
        {
            Console.WriteLine($"A pooled rate fell: the confirm run, of {pooled.Count} case(s).");
            return EvalRunner.RunAsync([.. pooled.Select(EvalCases.Named)], model, options.Model, options.Repeats, cancellation.Token);
        });
        Console.WriteLine(string.Join(Environment.NewLine, comparison.Verdict()));
        return 0;
    }

    /// <summary>
    /// Grades a committed run anew by the current checks and writes it back over itself: only its check outcomes and pass
    /// rates change. With --baseline its pass rates become the baseline, as after a run.
    /// </summary>
    private static async Task<int> RegradeAsync(string file, bool baseline)
    {
        string path = Path.GetFullPath(file);
        EvalRun before = EvalResults.ReadRun(path);
        EvalRun after = before.Regraded(PlainWords.FromGlossary());
        // A run lives in <feature>/runs/, named after when it started: written back, it lands on itself.
        var results = new EvalResults(Path.GetDirectoryName(Path.GetDirectoryName(path))!);
        string written = results.Write(after);
        Console.WriteLine($"Regraded: {written}");
        Console.WriteLine(string.Join(Environment.NewLine, after.PassRates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Key)}: {before.PassRates[rate.Key]:P0} -> {rate.Value:P0}")));
        if (baseline)
        {
            results.WriteBaseline(new Baseline(Path.GetFileName(written), after.PassRates));
            Console.WriteLine("Written as the new baseline too.");
        }

        Report(results, await EvalFingerprint.OfAsync(EvalCases.All, CancellationToken.None));
        return 0;
    }

    private static int Refuse(string why)
    {
        Console.WriteLine(why);
        return 2;
    }

    private static void Report(EvalResults results, string fingerprint)
    {
        GuardrailReport report = EvalGuardrails.Check(results, fingerprint, [.. EvalCases.All.Select(evalCase => evalCase.Name)]);
        Console.WriteLine(report.Summary);
        Console.WriteLine(report.Problems.Count == 0 ? "The guardrails hold." : string.Join(Environment.NewLine, report.Problems.Select(problem => $"  {problem}")));
    }
}
