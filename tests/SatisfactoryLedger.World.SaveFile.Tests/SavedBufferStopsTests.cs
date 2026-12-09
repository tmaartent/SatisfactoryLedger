using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using SatisfactorySaveNet.Abstracts.Maths.Vector;
using SatisfactorySaveNet.Abstracts.Model;

using static SatisfactoryLedger.World.SaveFile.Tests.HandBuiltSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SavedBufferStopsTests
{
    private static readonly string First = LevelPath + "Build_RailroadTrack_C_1";

    private static readonly string Second = LevelPath + "Build_RailroadTrack_C_2";

    private static IReadOnlyList<BufferStop> Read(params ComponentObject[] stops) =>
        SaveFileReader.RailsOf(SavedObjects([.. Tracks(), .. stops])).BufferStops;

    [Fact]
    public void A_buffer_stop_closes_the_track_end_it_is_joined_to()
    {
        BufferStop stop = Assert.Single(Read(BufferStop("1", new Vector3(30000, 0, 0), joinedTo: Second + ".TrackConnection1")));

        Assert.Equal((BuildableId.Of(LevelPath + "Build_RailroadEndStop_C_1"), new TrackEnd(BuildableId.Of(Second), 1)), (stop.Id, stop.End));
    }

    [Fact]
    public void A_buffer_stop_saved_without_its_join_closes_the_free_track_end_it_stands_on()
    {
        BufferStop stop = Assert.Single(Read(BufferStop("1", new Vector3(50, 0, 0))));

        Assert.Equal(new TrackEnd(BuildableId.Of(First), 0), stop.End);
    }

    [Fact]
    public void A_buffer_stop_standing_on_no_track_end_closes_nothing()
    {
        Assert.Empty(Read(BufferStop("1", new Vector3(10000, 0, 0))));
    }

    private static IEnumerable<ComponentObject> Tracks() =>
    [
        TrackActor(First, fromX: 0, toX: 10000),
        TrackActor(Second, fromX: 10000, toX: 20000),
        TrackConnection(First + ".TrackConnection0"),
        TrackConnection(First + ".TrackConnection1", Second + ".TrackConnection0"),
        TrackConnection(Second + ".TrackConnection0", First + ".TrackConnection1"),
        TrackConnection(Second + ".TrackConnection1"),
    ];

    private static ComponentObject[] BufferStop(string number, Vector3 at, string? joinedTo = null)
    {
        string path = LevelPath + "Build_RailroadEndStop_C_" + number;
        return
        [
            new ActorObject
            {
                TypePath = "/Game/FactoryGame/Buildable/Factory/Train/EndStop/Build_RailroadEndStop.Build_RailroadEndStop_C",
                ObjectReference = Reference(path),
                Position = at,
                Components = [Reference(path + ".TrackConnection0")],
            },
            joinedTo is null ? TrackConnection(path + ".TrackConnection0") : TrackConnection(path + ".TrackConnection0", joinedTo),
        ];
    }
}
