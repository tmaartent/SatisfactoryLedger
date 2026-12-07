namespace SatisfactoryLedger.MapExtractor;

internal sealed record MapNode(string Name, NodeKind Kind, string? ResourceClass, string? Purity, NodePosition? Position);