namespace SatisfactoryLedger.World.Domain;

public abstract record Station
{
    private Station(BuildableId id) => Id = id;

    public BuildableId Id { get; }

    public sealed record Truck(BuildableId Id) : Station(Id);

    public sealed record DronePort(BuildableId Id, StationFuel Fuel, IReadOnlyCollection<ItemId> ToSend) : Station(Id);
}
