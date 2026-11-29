namespace SatisfactoryLedger.Assistant.Evals.Running;

/// <summary>What a run is asked to do, from the command line.</summary>
/// <param name="Case">Only this case: a try, not a run to commit (the guardrail refuses a run without every case).</param>
/// <param name="Volume">The AppHost's Ollama volume; found by its name when left out.</param>
/// <param name="Results">Where to write the run; the committed folder when left out.</param>
/// <param name="Baseline">Also write the run's pass rates as the new baseline, on purpose.</param>
/// <param name="Regrade">Grade this committed run anew by the current checks instead, without the model.</param>
internal sealed record RunOptions(
    string? Case = null,
    int Repeats = 3,
    string Model = "qwen2.5:7b",
    string? Volume = null,
    string? Results = null,
    bool Baseline = false,
    string? Regrade = null)
{
    public const string Usage = """
        Runs the eval set of explain a finding against Qwen on Ollama (ADR-0035) and writes the run.
        Needs Docker with the GPU, and the AppHost's Ollama volume with the model in it.

          --case <name>     only this case: a trial, written to the git-ignored trials/
          --repeats <n>     answers per case (3)
          --model <name>    the Ollama model (qwen2.5:7b, as the AppHost runs)
          --volume <name>   the AppHost's Ollama volume, when there's more than one
          --results <dir>   where to write the run (evals/explain-a-finding, or its trials/)
          --baseline        also write the run's pass rates as the new baseline
          --regrade <run>   grade a committed run anew by the current checks, without the model;
                            with --baseline, its pass rates become the baseline
        """;

    /// <returns>The options; none when the arguments ask for help or aren't understood.</returns>
    public static RunOptions? Parse(IReadOnlyList<string> args)
    {
        var options = new RunOptions();
        for (int i = 0; i < args.Count; i++)
        {
            string? Value() => i + 1 < args.Count ? args[++i] : null;
            switch (args[i])
            {
                case "--case" when Value() is { } name:
                    options = options with { Case = name };
                    break;
                case "--repeats" when int.TryParse(Value(), out int repeats) && repeats > 0:
                    options = options with { Repeats = repeats };
                    break;
                case "--model" when Value() is { } model:
                    options = options with { Model = model };
                    break;
                case "--volume" when Value() is { } volume:
                    options = options with { Volume = volume };
                    break;
                case "--results" when Value() is { } results:
                    options = options with { Results = results };
                    break;
                case "--regrade" when Value() is { } run:
                    options = options with { Regrade = run };
                    break;
                case "--baseline":
                    options = options with { Baseline = true };
                    break;
                default:
                    return null;
            }
        }

        return options;
    }
}
