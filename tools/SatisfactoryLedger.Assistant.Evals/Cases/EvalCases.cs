namespace SatisfactoryLedger.Assistant.Evals.Cases;

internal static class EvalCases
{
    public static IReadOnlyList<EvalCase> All { get; } = [.. PredictableCases.All, .. PredictableCases.SeveralStarts, .. AdvancedCases.All];

    public static EvalCase Named(string name) => All.Single(evalCase => evalCase.Name == name);
}
