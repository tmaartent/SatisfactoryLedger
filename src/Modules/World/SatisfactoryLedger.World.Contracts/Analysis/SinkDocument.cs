namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record SinkDocument(
    string Id, IReadOnlyList<string>? Burns = null, bool LeftoversOnly = false, double? BurnRate = null, InventoryDocument? Inventory = null,
    string? FuelBelt = null) : FlowNodeDocument(Id);