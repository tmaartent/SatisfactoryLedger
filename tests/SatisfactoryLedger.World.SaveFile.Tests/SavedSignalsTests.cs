using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using SatisfactorySaveNet.Abstracts.Model;
using SatisfactorySaveNet.Abstracts.Model.Properties;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;
using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedSignalsTests
{
    private static readonly string Approach = LevelPath + "Build_RailroadTrack_C_1";

    private static readonly string Beyond = LevelPath + "Build_RailroadTrack_C_2";

    private static Signal Only(params ComponentObject[] signals) =>
        Assert.Single(SaveFileReader.RailsOf(SavedObjects([.. Tracks(), .. signals])).Signals);

    [Fact]
    public void A_block_signal_reads_as_a_block_signal_with_the_track_ends_it_guards_and_observes()
    {
        Signal signal = Only(SignalActor("Build_RailroadBlockSignal_C", guarded: Approach + ".TrackConnection1", observed: Beyond + ".TrackConnection0"));

        Assert.Equal(SignalKind.Block, signal.Kind);
        Assert.Equal([new TrackEnd(BuildableId.Of(Approach), 1)], signal.Guarded);
        Assert.Equal([new TrackEnd(BuildableId.Of(Beyond), 0)], signal.Observed);
    }

    [Fact]
    public void A_signal_reads_where_it_stands_in_metres_whatever_track_it_is_on()
    {
        ActorObject actor = SignalActor("Build_RailroadBlockSignal_C", guarded: Approach + ".TrackConnection1", observed: Beyond + ".TrackConnection0");
        actor.Position = new SatisfactorySaveNet.Abstracts.Maths.Vector.Vector3(120_000, -45_050, 1_200);

        Assert.Equal(new PointInMetres(1200, -450.5, 12), Only(actor).StandsAt);
    }

    [Fact]
    public void A_path_signal_reads_as_a_path_signal()
    {
        Signal signal = Only(SignalActor("Build_RailroadPathSignal_C", guarded: Approach + ".TrackConnection1", observed: Beyond + ".TrackConnection0"));

        Assert.Equal(SignalKind.Path, signal.Kind);
    }

    [Fact]
    public void A_signal_facing_back_along_the_track_guards_and_observes_the_other_way()
    {
        Signal signal = Only(SignalActor("Build_RailroadBlockSignal_C", guarded: Beyond + ".TrackConnection0", observed: Approach + ".TrackConnection1"));

        Assert.Equal([new TrackEnd(BuildableId.Of(Approach), 1)], signal.Observed);
    }

    [Fact]
    public void A_signal_of_a_two_way_pair_reads_as_two_way()
    {
        Signal signal = Only(SignalActor("Build_RailroadBlockSignal_C", guarded: Approach + ".TrackConnection1", observed: Beyond + ".TrackConnection0", twoWay: true));

        Assert.True(signal.IsTwoWay);
    }

    [Fact]
    public void A_signal_saved_without_its_pairing_is_one_way()
    {
        Signal signal = Only(SignalActor("Build_RailroadBlockSignal_C", guarded: Approach + ".TrackConnection1", observed: Beyond + ".TrackConnection0"));

        Assert.False(signal.IsTwoWay);
    }

    [Fact]
    public void The_test_worlds_hold_no_signals()
    {
        Assert.Equal((0, 0), (Save.Rails.Signals.Count, PipeTestWorldSave.Rails.Signals.Count));
    }

    private static IEnumerable<ComponentObject> Tracks() =>
    [
        TrackActor(Approach),
        TrackActor(Beyond),
        TrackConnection(Approach + ".TrackConnection0"),
        TrackConnection(Approach + ".TrackConnection1", Beyond + ".TrackConnection0"),
        TrackConnection(Beyond + ".TrackConnection0", Approach + ".TrackConnection1"),
        TrackConnection(Beyond + ".TrackConnection1"),
    ];

    private static ActorObject SignalActor(string className, string guarded, string observed, bool twoWay = false) => new()
    {
        TypePath = $"/Game/FactoryGame/Buildable/Factory/Train/Signal/{className}.{className}",
        ObjectReference = Reference(LevelPath + className + "_1"),
        Properties =
        [
            References("mGuardedConnections", guarded),
            References("mObservedConnections", observed),
            .. twoWay ? new Property[] { new BoolProperty { Name = "mIsBiDirectional", Value = 1 } } : [],
        ],
    };
}
