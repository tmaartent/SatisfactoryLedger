using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Vehicles;

internal static class SnapshotToVehiclePathsDocument
{
    extension(VehiclePathsDocument)
    {
        public static VehiclePathsDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new VehiclePathsDocument(VehiclePathsDocument.CurrentVersion, snapshot.VehiclePaths);
        }
    }
}
