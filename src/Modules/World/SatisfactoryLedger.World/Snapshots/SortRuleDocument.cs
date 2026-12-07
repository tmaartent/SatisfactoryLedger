using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record SortRuleDocument(int Output, SortRuleKind Kind, string? Item = null);