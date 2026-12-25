using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Drones;

internal static class SnapshotToDronesDocument
{
    extension(DronesDocument)
    {
        public static DronesDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new DronesDocument(DronesDocument.CurrentVersion, snapshot.Drones);
        }
    }
}
