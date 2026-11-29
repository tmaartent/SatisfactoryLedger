namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>Every eval case of explain a finding (ADR-0035): the predictable ones, then the advanced.</summary>
internal static class EvalCases
{
    public static IReadOnlyList<EvalCase> All { get; } = [.. PredictableCases.All, .. AdvancedCases.All];

    public static EvalCase Named(string name) => All.Single(evalCase => evalCase.Name == name);
}
