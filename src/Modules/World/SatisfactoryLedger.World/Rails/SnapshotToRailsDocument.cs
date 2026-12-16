using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class SnapshotToRailsDocument
{
    extension(Wire.RailsDocument)
    {
        public static Wire.RailsDocument From(SnapshotDocument snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return new Wire.RailsDocument(Wire.RailsDocument.CurrentVersion, snapshot.Rails);
        }
    }
}
