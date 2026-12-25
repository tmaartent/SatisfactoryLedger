namespace SatisfactoryLedger.World.Domain;

public sealed record StationFuel(IReadOnlyList<ItemId> InSlot, BuildableId? Belt);
