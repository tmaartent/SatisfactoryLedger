namespace SatisfactoryLedger.PipeProbe;

/// <summary>What one check found in the save: how often it hits, and the hits to look at in the game.</summary>
/// <param name="Rule">The Pipeline Manual's rule number(s) and page.</param>
/// <param name="Count">How often it hits, in what <paramref name="Unit"/> counts.</param>
/// <param name="Notes">What else the count needs to be read right: variants, what couldn't be checked.</param>
internal sealed record RuleResult(string Rule, string Name, int Count, string Unit, IReadOnlyList<Hit> Hits, IReadOnlyList<string> Notes);
