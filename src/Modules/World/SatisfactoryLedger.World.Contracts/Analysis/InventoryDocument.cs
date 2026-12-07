namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record InventoryDocument(
    InventoryKind Kind,
    decimal Size,
    IReadOnlyDictionary<string, decimal> Holds,
    IReadOnlyDictionary<string, int> StackSizes,
    IReadOnlyDictionary<string, double>? Arriving = null);
