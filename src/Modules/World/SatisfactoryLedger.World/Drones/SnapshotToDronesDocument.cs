using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Snapshots;

using DronePortDocument = SatisfactoryLedger.World.Contracts.Drones.DronePortDocument;

namespace SatisfactoryLedger.World.Drones;

internal static class SnapshotToDronesDocument
{
    extension(DronesDocument)
    {
        public static DronesDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new DronesDocument(DronesDocument.CurrentVersion, snapshot.Drones is { } drones ? WithWhatEachPortHas(drones, snapshot) : null);
        }
    }

    private static DroneLayoutDocument WithWhatEachPortHas(DroneLayoutDocument drones, SnapshotDocument snapshot)
    {
        var stations = new Stations(snapshot.ToWorldGraph());
        return drones with
        {
            Ports =
            [
                .. drones.Ports.Select(port => (Document: port, Station: StationOf(port))).Select(port => port.Document with
                {
                    CanRefuel = stations.CanRefuel(port.Station.Fuel),
                    HasCargoToSend = stations.HasCargoToSend(port.Station),
                }),
            ],
            FuelMetresPerSecond = snapshot.DronePorts?
                .SelectMany(port => port.FuelMetresPerSecond ?? new Dictionary<string, decimal>())
                .DistinctBy(fuel => fuel.Key, StringComparer.Ordinal)
                .ToDictionary(StringComparer.Ordinal),
        };
    }

    private static Station.DronePort StationOf(DronePortDocument port) => new(
        BuildableId.Of(port.Id),
        new StationFuel([.. port.FuelInSlot.Select(ItemId.Of)], port.FuelBelt is { } belt ? BuildableId.Of(belt) : null),
        [.. port.ToSend.Keys.Select(ItemId.Of)]);
}
