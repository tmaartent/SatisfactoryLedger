namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record Vehicle(BuildableId Id, VehicleType Type, string Name, IReadOnlyList<BuildableId> Stops)
{
    public string? Error { get; init; }

    public ItemId? Fuel { get; init; }
}
