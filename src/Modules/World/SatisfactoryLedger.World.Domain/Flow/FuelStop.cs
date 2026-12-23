namespace SatisfactoryLedger.World.Domain.Flow;

internal sealed record FuelStop(int Station, int Edge, IReadOnlySet<ItemId>? Burns);
