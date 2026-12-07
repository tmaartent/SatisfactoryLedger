namespace SatisfactoryLedger.World.Domain;

public sealed record SortRule(int Output, SortRuleKind Kind, ItemId? Item = null);