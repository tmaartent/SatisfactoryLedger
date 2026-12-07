namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record ResourceNodeTable(string GameVersion, IReadOnlyList<ResourceNode> Nodes);