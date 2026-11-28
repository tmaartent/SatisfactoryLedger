using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.Evals.Cases;
using SatisfactoryLedger.Assistant.Evals.Results;
using SatisfactoryLedger.Assistant.Evals.Running;
using SatisfactoryLedger.Assistant.Explaining;

namespace SatisfactoryLedger.Assistant.Evals;

/// <summary>
/// The eval runner (ADR-0035), run by hand: dotnet run --project tools/SatisfactoryLedger.Assistant.Evals. It starts
/// Ollama with the GPU, runs every case, writes the run, and with --baseline the baseline too.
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

        IReadOnlyList<EvalCase> cases = options.Case is null ? EvalCases.All : [EvalCases.Named(options.Case)];
        EvalResults results = options.Results is null ? EvalResults.Committed(EvalResults.ExplainAFinding) : new EvalResults(options.Results);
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
        Console.WriteLine(string.Join(Environment.NewLine, run.PassRates.Select(rate => $"  {rate.Key}: {rate.Value:P0}")));
        if (options.Baseline)
        {
            results.WriteBaseline(new Baseline(Path.GetFileName(file), run.PassRates));
            Console.WriteLine("Written as the new baseline too.");
        }

        // What CI will say of it once committed.
        GuardrailReport report = EvalGuardrails.Check(results, ExplanationPrompt.Fingerprint, [.. EvalCases.All.Select(evalCase => evalCase.Name)]);
        Console.WriteLine(report.Summary);
        Console.WriteLine(report.Problems.Count == 0 ? "The guardrails hold." : string.Join(Environment.NewLine, report.Problems.Select(problem => $"  {problem}")));
        return 0;
    }
}
