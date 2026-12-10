namespace SatisfactoryLedger.Assistant.Evals.Running;

internal sealed record RunOptions(
    string? Case = null,
    int Repeats = 3,
    string Model = "qwen2.5:7b",
    string Volume = "satisfactory-ledger-ollama",
    string? Results = null,
    bool Baseline = false,
    string? Regrade = null,
    string? Verdict = null)
{
    public const string Usage = """
        Runs the eval set of explain a finding against Qwen on Ollama (ADR-0035) and writes the run.
        Needs Docker with the GPU; the model comes from the Ollama volume every checkout's AppHost shares.

          --case <name>     only this case: a trial, written to the git-ignored trials/
          --repeats <n>     answers per case (3)
          --model <name>    the Ollama model (qwen2.5:7b, as the AppHost runs)
          --volume <name>   the Ollama volume (satisfactory-ledger-ollama, the AppHost's)
          --results <dir>   where to write the run (evals/explain-a-finding, or its trials/)
          --baseline        also write the run's pass rates as the new baseline
          --regrade <run>   grade a committed run anew by the current checks, without the model;
                            with --baseline, its pass rates become the baseline
          --verdict <run>   keep or drop for a committed run, against the committed run before it,
                            without the model: on the judgements when both runs are judged;
                            with --baseline, a kept run's pass rates become the baseline
        """;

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
                case "--verdict" when Value() is { } run:
                    options = options with { Verdict = run };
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
