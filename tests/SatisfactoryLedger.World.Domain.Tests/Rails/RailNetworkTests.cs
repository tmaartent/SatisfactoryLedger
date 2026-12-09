using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

public class RailNetworkTests
{
    private static string[] TracksOf(RailNetwork network) => [.. network.Tracks.Select(track => track.Id.Id).Order(StringComparer.Ordinal)];

    [Fact]
    public void Tracks_joined_end_to_end_are_one_rail_network()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("c").Line("a", "b", "c").Build();

        Assert.Equal(["a", "b", "c"], TracksOf(Assert.Single(layout.Networks)));
    }

    [Fact]
    public void Tracks_that_are_not_joined_are_separate_rail_networks()
    {
        RailLayout layout = new RailLayoutBuilder().Track("a").Track("b").Track("spur").Line("a", "b").Build();

        Assert.Equal([["a", "b"], ["spur"]], layout.Networks.Select(TracksOf));
    }

    [Fact]
    public void A_switch_joins_every_track_it_leads_to_into_one_rail_network()
    {
        RailLayout layout = new RailLayoutBuilder().Track("main").Track("left").Track("right")
            .Join("main", 1, "left", 0).Join("main", 1, "right", 0)
            .Build();

        Assert.Equal(["left", "main", "right"], TracksOf(Assert.Single(layout.Networks)));
    }

    [Fact]
    public void The_largest_rail_network_comes_first()
    {
        RailLayout layout = new RailLayoutBuilder().Track("spur").Track("a").Track("b").Track("c").Line("a", "b", "c").Build();

        Assert.Equal(["a", "b", "c"], TracksOf(layout.Networks[0]));
    }

    [Fact]
    public void A_world_without_tracks_has_no_rail_network()
    {
        Assert.Empty(new RailLayoutBuilder().Build().Networks);
    }
}
