using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A26")]
public class StationRiskTests
{
    [Fact]
    public void A_station_on_a_stub_facing_away_from_the_only_track_into_it_is_reached_only_backwards()
    {
        RailLayout layout = new RailLayoutBuilder().Track("stub").Track("line").Line("stub", "line")
            .BufferStop("stub end", "stub", 0).BufferStop("line end", "line", 1)
            .Station("Copper Hill", "stub")
            .Build();

        RailDesignRisk risk = Assert.Single(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));

        Assert.Equal(
            (RailRiskSite.Station, "Copper Hill", new PointInMetres(0, 0, 0)),
            (risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Equal(["stub"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void The_same_station_built_the_other_way_round_is_reached()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .BufferStop("line end", "line", 0).BufferStop("stub end", "stub", 1)
            .Station("Copper Hill", "stub")
            .Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void A_station_a_train_reaches_only_past_a_signal_from_behind_is_reached_only_backwards()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .BufferStop("line end", "line", 0).BufferStop("stub end", "stub", 1)
            .Signal("facing out", SignalKind.Block, "stub", "line")
            .Station("Copper Hill", "stub")
            .Build();

        Assert.Single(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void Signals_facing_both_ways_at_one_point_dont_keep_trains_from_the_station()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .BufferStop("line end", "line", 0).BufferStop("stub end", "stub", 1)
            .Signal("facing out", SignalKind.Block, "stub", "line")
            .Signal("facing in", SignalKind.Block, "line", "stub")
            .Station("Copper Hill", "stub")
            .Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void A_station_built_backwards_with_its_platform_row_ending_at_a_buffer_stop_is_reached_only_backwards()
    {
        RailLayout layout = new RailLayoutBuilder().Track("platform").Track("stub").Track("line").Line("platform", "stub", "line")
            .BufferStop("row end", "platform", 0).BufferStop("line end", "line", 1)
            .Station("Copper Hill", "stub", ("freight", PlatformKind.Freight, "platform"))
            .Build();

        RailDesignRisk risk = Assert.Single(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));

        Assert.Equal(["stub", "platform"], risk.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void The_same_station_with_platforms_built_the_right_way_round_is_reached()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Track("platform").Line("line", "stub", "platform")
            .BufferStop("line end", "line", 0).BufferStop("row end", "platform", 1)
            .Station("Copper Hill", "stub", ("freight", PlatformKind.Freight, "platform"))
            .Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void A_station_whose_network_is_only_its_own_track_and_platforms_has_no_rest_of_the_network_to_be_reached_from()
    {
        RailLayout layout = new RailLayoutBuilder().Track("platform").Track("stub").Line("platform", "stub")
            .Station("Copper Hill", "stub", ("freight", PlatformKind.Freight, "platform"))
            .Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void A_signal_flagged_two_way_in_the_save_but_without_a_signal_facing_back_keeps_trains_from_the_station()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .BufferStop("line end", "line", 0).BufferStop("stub end", "stub", 1)
            .Signal("facing out", SignalKind.Block, "stub", "line", twoWay: true)
            .Station("Copper Hill", "stub")
            .Build();

        Assert.Single(Of(layout, RailDesignRiskKind.StationReachedOnlyBackwards));
    }

    [Fact]
    public void A_station_at_the_end_of_a_stub_with_a_buffer_stop_is_a_dead_end_station()
    {
        RailLayout layout = CoalMineWithATurningLoopWestOfCopperHill().BufferStop("stub end", "stub", 1).Build();

        RailDesignRisk risk = Assert.Single(Of(layout, RailDesignRiskKind.DeadEndStation));

        Assert.Equal(
            (RailRiskSite.Station, "Copper Hill", new PointInMetres(200, 0, 0)),
            (risk.Site, risk.SitsAt.Id, risk.Place));
        Assert.Empty(risk.Trains);
    }

    [Fact]
    public void The_same_station_with_a_turning_loop_past_it_is_not_a_dead_end()
    {
        RailLayout layout = CoalMineWithATurningLoopWestOfCopperHill().Track("east loop").Join("stub", 1, "east loop", 0).Join("stub", 1, "east loop", 1).Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.DeadEndStation));
    }

    [Fact]
    public void A_dead_end_station_names_the_one_headed_trains_that_stop_there()
    {
        RailLayout layout = CoalMineWithATurningLoopWestOfCopperHill().BufferStop("stub end", "stub", 1)
            .Train("Coal Express", "L F", "Coal Mine", "Copper Hill")
            .Train("Ore Shuttle", "L F <L", "Coal Mine", "Copper Hill")
            .Train("Iron Run", "L F", "Coal Mine")
            .Build();

        RailDesignRisk risk = Assert.Single(Of(layout, RailDesignRiskKind.DeadEndStation));

        Assert.Equal(["Coal Express"], risk.Trains);
    }

    [Fact]
    public void A_lone_station_on_its_network_has_no_other_station_to_reach_and_is_not_a_dead_end_station()
    {
        RailLayout layout = new RailLayoutBuilder().Track("line").Track("stub").Line("line", "stub")
            .BufferStop("line end", "line", 0).BufferStop("stub end", "stub", 1)
            .Station("Copper Hill", "stub")
            .Build();

        Assert.Empty(Of(layout, RailDesignRiskKind.DeadEndStation));
    }

    private static RailLayoutBuilder CoalMineWithATurningLoopWestOfCopperHill() => new RailLayoutBuilder()
        .Track("mine").Track("line").Track("stub").Track("west loop").Line("mine", "line", "stub")
        .Join("west loop", 0, "mine", 0).Join("west loop", 1, "mine", 0)
        .Station("Coal Mine", "mine").Station("Copper Hill", "stub");

    private static IEnumerable<RailDesignRisk> Of(RailLayout layout, RailDesignRiskKind kind) =>
        RailDesignRisks.Find(layout).Risks.Where(risk => risk.Kind == kind);
}
