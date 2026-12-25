using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Vehicles;

internal static class SnapshotToVehiclePathsDocument
{
    extension(VehiclePathsDocument)
    {
        public static VehiclePathsDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new VehiclePathsDocument(VehiclePathsDocument.CurrentVersion, snapshot.VehiclePaths is { } paths ? WithWhereVehiclesCanRefuel(paths, snapshot) : null);
        }
    }

    private static VehiclePathLayoutDocument WithWhereVehiclesCanRefuel(VehiclePathLayoutDocument paths, SnapshotDocument snapshot)
    {
        var stations = new Stations(snapshot.ToWorldGraph());
        Dictionary<string, StationFuel?> fuelAt = DocumentToVehiclePathLayout.LayoutOf(paths).Stations.ToDictionary(station => station.Id.Id, station => station.Fuel);
        return paths with
        {
            Stations =
            [
                .. paths.Stations.Select(station => station with
                {
                    CanRefuel = fuelAt[station.Id] is { } fuel ? stations.CanRefuel(fuel) : CanRefuelInAnOlderSnapshot(station.Id, snapshot),
                }),
            ],
        };
    }

    private static bool? CanRefuelInAnOlderSnapshot(string station, SnapshotDocument snapshot) =>
        snapshot.Buildables.FirstOrDefault(buildable => buildable.Id == station)?.Burns switch
        {
            null => null,
            { Count: > 0 } => true,
            _ => snapshot.Connections.Any(connection => connection.To == station) ? null : false,
        };
}
