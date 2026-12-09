using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Checks;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Evals.Running;

namespace SatisfactoryLedger.Assistant.Evals;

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

        if (options.Verdict is { } verdict)
        {
            return options is { Case: null, Regrade: null } ? Verdict(verdict, options.Baseline) : Refuse("A verdict is of a whole committed run: leave out --case and --regrade.");
        }

        if (options.Regrade is { } regrade)
        {
            return options.Case is null ? await RegradeAsync(regrade, options.Baseline) : Refuse("A regrade is of a whole run: leave out --case.");
        }

        IReadOnlyList<EvalCase> cases = options.Case is null ? EvalCases.All : [EvalCases.Named(options.Case)];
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

        string file = results.Write(run);
        Console.WriteLine($"Written: {file}");
        string? previousCommittedRun = committed.RunBefore(file);
        RunComparison? comparison = previousCommittedRun is null
            ? null
            : await RunComparison.JudgeAsync(Path.GetFileName(previousCommittedRun), EvalResults.ReadRun(previousCommittedRun), run, pooled =>
            {
                Console.WriteLine($"A pooled rate fell: the confirm run, of {pooled.Count} case(s).");
                return EvalRunner.RunAsync([.. pooled.Select(EvalCases.Named)], model, options.Model, options.Repeats, cancellation.Token);
            });
        if (comparison?.Recorded is { } confirm)
        {
            results.Write(run with { Confirm = confirm });
            Console.WriteLine($"Written again, with the confirm run's pooled pass rates: {file}");
        }

        Console.WriteLine(string.Join(Environment.NewLine, run.PassRates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Key)}: {rate.Value:P0}")));
        if (options.Baseline)
        {
            results.WriteBaseline(new Baseline(Path.GetFileName(file), run.PassRates));
            Console.WriteLine("Written as the new baseline too.");
        }

        ReportGuardrails(results, run.PromptFingerprint);
        Console.WriteLine(comparison is null ? "No previous committed run to compare with: nothing to keep or drop." : string.Join(Environment.NewLine, comparison.Verdict()));
        return 0;
    }

    private static int Verdict(string file, bool baseline)
    {
        EvalResults committed = EvalResults.Committed(EvalResults.ExplainAFinding);
        string path = Path.GetFullPath(file);
        if (!committed.RunFiles().Contains(path, StringComparer.OrdinalIgnoreCase))
        {
            return Refuse($"A verdict is of a committed run, one in {Path.Combine(committed.Folder, "runs")}.");
        }

        if (committed.RunBefore(path) is not { } previous)
        {
            Console.WriteLine($"No committed run before {Path.GetFileName(path)}: nothing to keep or drop.");
            return 0;
        }

        EvalRun run = EvalResults.ReadRun(path);
        RunComparison comparison = RunComparison.Of(Path.GetFileName(previous), EvalResults.ReadRun(previous), run);
        Console.WriteLine(string.Join(Environment.NewLine, comparison.Verdict()));
        if (baseline)
        {
            if (comparison.Keep)
            {
                committed.WriteBaseline(new Baseline(Path.GetFileName(path), run.PassRates));
            }

            Console.WriteLine(comparison.Keep ? "Kept: written as the new baseline." : "Dropped: the baseline stays.");
        }

        return 0;
    }

    private static async Task<int> RegradeAsync(string file, bool baseline)
    {
        string path = Path.GetFullPath(file);
        EvalRun before = EvalResults.ReadRun(path);
        EvalRun after = before.Regraded(PlainWords.FromGlossary());
        string runsFolder = Path.GetDirectoryName(path)!;
        string featureFolder = Path.GetDirectoryName(runsFolder)!;
        var results = new EvalResults(featureFolder);
        string written = results.Write(after);
        Console.WriteLine($"Regraded: {written}");
        Console.WriteLine(string.Join(Environment.NewLine, after.PassRates.Select(rate => $"  {ExplanationChecks.NameOf(rate.Key)}: {before.PassRates[rate.Key]:P0} -> {rate.Value:P0}")));
        if (baseline)
        {
            results.WriteBaseline(new Baseline(Path.GetFileName(written), after.PassRates));
            Console.WriteLine("Written as the new baseline too.");
        }

        ReportGuardrails(results, await EvalFingerprint.OfAsync(EvalCases.All, CancellationToken.None));
        return 0;
    }

    private static int Refuse(string why)
    {
        Console.WriteLine(why);
        return 2;
    }

    private static void ReportGuardrails(EvalResults results, string fingerprint)
    {
        GuardrailReport report = EvalGuardrails.Check(results, fingerprint, [.. EvalCases.All.Select(evalCase => evalCase.Name)]);
        Console.WriteLine(report.Summary);
        Console.WriteLine(report.Problems.Count == 0 ? "The guardrails hold." : string.Join(Environment.NewLine, report.Problems.Select(problem => $"  {problem}")));
    }
}
