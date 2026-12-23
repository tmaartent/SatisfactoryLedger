namespace SatisfactoryLedger.World.Contracts.Analysis;

public sealed record UnknownSourceDocument(
    string Id, IReadOnlyDictionary<string, double> Stock, Carries Carries, IReadOnlyList<string>? Burns = null, double? BurnRate = null,
    InventoryDocument? Inventory = null, IReadOnlyList<string>? Cargo = null, string? FuelBelt = null) : FlowNodeDocument(Id);