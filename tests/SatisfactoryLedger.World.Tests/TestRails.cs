using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

internal static class TestRails
{
    public static Wire.RailsResult RailsOf(SnapshotDocument snapshot) => Wire.RailsResult.Compute(Wire.RailsDocument.From(snapshot));
}
