namespace SatisfactoryLedger.MapExtractor;

internal sealed record ResourceNodeEntry(string Name, NodeKind Kind, string Resource, Purity Purity, NodePosition? Position);