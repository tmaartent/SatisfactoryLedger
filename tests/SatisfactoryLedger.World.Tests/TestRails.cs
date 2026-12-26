using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

internal static class TestRails
{
    public static Wire.RailsResult RailsOf(SnapshotDocument snapshot) => Wire.RailsResult.Compute(Wire.RailsDocument.From(snapshot));

    public static SnapshotDocument WithTrain(double southMetres = 16)
    {
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        SavedRails rails = new(
            [Straight("north", 0, 16), Straight("south", 16, 16 + southMetres)],
            [new TrackJoin(new TrackEnd(BuildableId.Of("north"), 1), new TrackEnd(BuildableId.Of("south"), 0))])
        {
            Signals = [new Signal(BuildableId.Of("signal"), SignalKind.Block, [new TrackEnd(BuildableId.Of("north"), 1)], [new TrackEnd(BuildableId.Of("south"), 0)], IsTwoWay: false)],
            Stations =
            [
                new TrainStation(BuildableId.Of("north"), "Copper Hill", BuildableId.Of("north"), dockedTravellingEast, []) { Identifier = BuildableId.Of("north identifier") },
                new TrainStation(BuildableId.Of("south"), "Coal Mine", BuildableId.Of("south"), dockedTravellingEast, []) { Identifier = BuildableId.Of("south identifier") },
            ],
            Trains =
            [
                new Train(
                    BuildableId.Of("train"),
                    "Coal Express",
                    [
                        new Car(BuildableId.Of("front"), CarKind.Locomotive, FacesBackwards: false),
                        new Car(BuildableId.Of("wagon"), CarKind.FreightWagon, FacesBackwards: false),
                        new Car(BuildableId.Of("back"), CarKind.Locomotive, FacesBackwards: true),
                    ],
                    [BuildableId.Of("north identifier"), BuildableId.Of("south identifier")]),
            ],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }

    public static SnapshotDocument WithSwitchAndBufferStop()
    {
        SavedRails rails = new(
            [Straight("main", 0, 50), Straight("left", 50, 150), Branching("right", 50, 120, 30)],
            [
                new TrackJoin(new TrackEnd(BuildableId.Of("main"), 1), new TrackEnd(BuildableId.Of("left"), 0)),
                new TrackJoin(new TrackEnd(BuildableId.Of("main"), 1), new TrackEnd(BuildableId.Of("right"), 0)),
            ])
        {
            BufferStops = [new BufferStop(BuildableId.Of("stop"), new TrackEnd(BuildableId.Of("left"), 1))],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }

    public static SavedTrack Branching(string id, double fromMetres, double toMetres, double asideMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, asideMetres * 100, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, asideMetres * 100, 0), along, along)]);
    }

    public static SavedTrack Straight(string id, double fromMetres, double toMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, 0, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, 0, 0), along, along)]);
    }

    public static SnapshotDocument WithSignal(SignalKind kind, bool twoWay = false)
    {
        TrackEnd approach = new(BuildableId.Of("approach"), 1);
        TrackEnd beyond = new(BuildableId.Of("beyond"), 0);
        SavedRails rails = new([Straight("approach", 0, 50), Straight("beyond", 50, 150)], [new TrackJoin(approach, beyond)])
        {
            Signals = [new Signal(BuildableId.Of("signal"), kind, [approach], [beyond], twoWay)],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }
}
