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
            problems.AddRange(ExplanationChecks.All.Where(check => !baseline.PassRates.ContainsKey(check))
                .Select(check => $"The baseline has no pass rate for {ExplanationChecks.NameOf(check)}: write it anew with --baseline."));
            problems.AddRange(baseline.PassRates.Where(rate => rate.Value is < 0 or > 1)
                .Select(rate => $"The baseline's {ExplanationChecks.NameOf(rate.Key)} isn't a pass rate."));
            problems.AddRange(baseline.PassRates
                .Where(rate => newest.PassRates.TryGetValue(rate.Key, out double now) && now < rate.Value - Rounding)
                .Select(rate => $"{name}: {ExplanationChecks.NameOf(rate.Key)} passes {newest.PassRates[rate.Key]:P0}, below the baseline's {rate.Value:P0}."));
        }

        List<string> flaky = [.. newest.Cases.Where(result => result.Flaky.Count > 0)
            .Select(result => $"{result.Name} ({string.Join(", ", result.Flaky.Select(ExplanationChecks.NameOf))})")];
        string held = baseline is null ? "no baseline" : $"the baseline of {baseline.Run}";
        return new GuardrailReport(
            problems,
            $"{runs.Count} run(s); the newest, {name}, held to {held}." + (flaky.Count == 0 ? "" : $" Flaky: {string.Join("; ", flaky)}."));
    }

    /// <summary>Why a run isn't valid: each problem, none when it is.</summary>
    private static IEnumerable<string> Invalid(EvalRun run)
    {
        foreach (CaseResult result in run.Cases.Where(result => result.Answers.Count != run.Repeats))
        {
            yield return $"\"{result.Name}\" has {result.Answers.Count} answers for {run.Repeats} repeats.";
        }

        foreach (Check check in ExplanationChecks.All)
        {
            if (run.Cases.SelectMany(result => result.Answers).Any(answer => !answer.Checks.ContainsKey(check)))
            {
                yield return $"an answer has no outcome for {ExplanationChecks.NameOf(check)}.";
            }

            if (!run.PassRates.ContainsKey(check))
            {
                yield return $"it has no pass rate for {ExplanationChecks.NameOf(check)}.";
            }
        }

        foreach (string problem in Unfollowed(run.PassRates, EvalRun.RatesOf([.. run.Cases.SelectMany(result => result.Answers)])))
        {
            yield return $"its {problem}";
        }

        foreach (CaseResult result in run.Cases)
        {
            IReadOnlyDictionary<Check, double> rates = EvalRun.RatesOf(result.Answers);
            foreach (string problem in Unfollowed(result.PassRates, rates))
            {
                yield return $"\"{result.Name}\": its {problem}";
            }

            if (!result.Flaky.Order().SequenceEqual(CaseResult.FlakyIn(rates).Order()))
            {
                yield return $"\"{result.Name}\": its flaky checks don't follow from its answers.";
            }
        }
    }

    /// <summary>The pass rates recorded that differ from those the answers give.</summary>
    private static IEnumerable<string> Unfollowed(IReadOnlyDictionary<Check, double> recorded, IReadOnlyDictionary<Check, double> answers) =>
        answers
            .Where(rate => recorded.TryGetValue(rate.Key, out double written) && Math.Abs(written - rate.Value) > Rounding)
            .Select(rate => $"{ExplanationChecks.NameOf(rate.Key)} pass rate doesn't follow from its answers ({rate.Value:P0}).");
}
