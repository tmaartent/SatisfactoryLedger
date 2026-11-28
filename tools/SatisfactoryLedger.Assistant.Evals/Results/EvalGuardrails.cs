using System.Text.Json;

using SatisfactoryLedger.Assistant.Evals.Checks;

namespace SatisfactoryLedger.Assistant.Evals.Results;

/// <summary>
/// The guardrails CI checks on every PR, without a model (ADR-0035):
/// <list type="bullet">
/// <item>every committed run, and the baseline, is valid: each case has an answer per repeat, each answer an outcome
/// per check, and the pass rates follow from the answers;</item>
/// <item>the newest run has every current case, reaches the baseline on every check, and was made with the current
/// prompt, so a prompt change can't be merged unevaluated.</item>
/// </list>
/// With no run committed yet there is nothing to hold to: they pass, and say so. Once there is one, a baseline must be too.
/// </summary>
internal static class EvalGuardrails
{
    /// <summary>A pass rate within this of the baseline reaches it: the results round rates to four places.</summary>
    private const double Rounding = 1e-4;

    public static GuardrailReport Check(EvalResults results, string fingerprint, IReadOnlyCollection<string> cases)
    {
        IReadOnlyList<string> files = results.RunFiles();
        if (files.Count == 0)
        {
            return new GuardrailReport([], $"No eval run is committed yet in {results.Folder}: nothing to hold to until the first run and its baseline.");
        }

        List<string> problems = [];
        List<(string File, EvalRun Run)> runs = [];
        foreach (string file in files)
        {
            try
            {
                EvalRun run = EvalResults.ReadRun(file);
                problems.AddRange(Invalid(run).Select(problem => $"{Path.GetFileName(file)}: {problem}"));
                runs.Add((file, run));
            }
            catch (JsonException unreadable)
            {
                problems.Add($"{Path.GetFileName(file)} isn't a run: {unreadable.Message}");
            }
        }

        Baseline? baseline = null;
        try
        {
            baseline = results.ReadBaseline();
        }
        catch (JsonException unreadable)
        {
            problems.Add($"The baseline isn't one: {unreadable.Message}");
        }

        if (runs.Count == 0)
        {
            return new GuardrailReport(problems, "No run could be read.");
        }

        (string newestFile, EvalRun newest) = runs[^1];
        string name = Path.GetFileName(newestFile);
        if (newest.PromptFingerprint != fingerprint)
        {
            problems.Add($"{name} was made with another prompt ({newest.PromptFingerprint}), not the current one ({fingerprint}): run the eval with this prompt and commit the run.");
        }

        HashSet<string> ran = [.. newest.Cases.Select(result => result.Name)];
        problems.AddRange(cases.Where(evalCase => !ran.Contains(evalCase)).Select(evalCase => $"{name} has no answers for the case \"{evalCase}\"."));
        problems.AddRange(ran.Where(evalCase => !cases.Contains(evalCase)).Select(evalCase => $"{name} has a case \"{evalCase}\" that the eval set no longer has."));

        if (baseline is null)
        {
            problems.Add("There's a run but no baseline: write one on purpose with --baseline.");
        }
        else
        {
            problems.AddRange(baseline.PassRates
                .Where(rate => !ExplanationChecks.All.Contains(rate.Key) || rate.Value is < 0 or > 1)
                .Select(rate => $"The baseline's {rate.Key} isn't a check's pass rate."));
            problems.AddRange(baseline.PassRates
                .Where(rate => newest.PassRates.GetValueOrDefault(rate.Key) < rate.Value - Rounding)
                .Select(rate => $"{name}: {rate.Key} passes {newest.PassRates.GetValueOrDefault(rate.Key):P0}, below the baseline's {rate.Value:P0}."));
        }

        string held = baseline is null ? "no baseline" : $"the baseline of {baseline.Run}";
        return new GuardrailReport(problems, $"{runs.Count} run(s); the newest, {name}, held to {held}.");
    }

    /// <summary>Why a run isn't valid: each problem, none when it is.</summary>
    private static IEnumerable<string> Invalid(EvalRun run)
    {
        foreach (CaseResult result in run.Cases.Where(result => result.Answers.Count != run.Repeats))
        {
            yield return $"\"{result.Name}\" has {result.Answers.Count} answers for {run.Repeats} repeats.";
        }

        foreach (string check in ExplanationChecks.All)
        {
            if (run.Cases.SelectMany(result => result.Answers).Any(answer => !answer.Checks.ContainsKey(check)))
            {
                yield return $"an answer has no outcome for {check}.";
            }
        }

        IReadOnlyDictionary<string, double> rates = EvalRun.RatesOf(run.Cases, ExplanationChecks.All);
        foreach ((string check, double rate) in rates.Where(rate => Math.Abs(run.PassRates.GetValueOrDefault(rate.Key, -1) - rate.Value) > Rounding))
        {
            yield return $"its {check} pass rate doesn't follow from its answers ({rate:P0}).";
        }
    }
}
