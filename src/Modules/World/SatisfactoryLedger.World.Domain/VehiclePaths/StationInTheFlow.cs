namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record StationInTheFlow(
    IReadOnlyList<ItemId>? InSlot,
    IReadOnlyDictionary<ItemId, decimal>? Stock,
    IReadOnlySet<ItemId> BeltsBring);
