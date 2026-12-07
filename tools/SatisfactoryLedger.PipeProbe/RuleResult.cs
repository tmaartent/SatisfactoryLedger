namespace SatisfactoryLedger.PipeProbe;

internal sealed record RuleResult(string Rule, string Name, int Count, string Unit, IReadOnlyList<Hit> Hits, IReadOnlyList<string> Notes);
