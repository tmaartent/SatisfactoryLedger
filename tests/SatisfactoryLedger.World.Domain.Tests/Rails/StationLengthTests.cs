using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Domain.Tests.Rails;

[Trait("Rule", "BR-A27")]
public class StationLengthTests
{
    [Fact]
    public void A_64_m_train_at_a_station_with_one_platform_is_longer_than_its_platforms()
    {
        TrainRisk risk = Assert.Single(Of(DepotWithPlatforms(1), TrainRiskKind.LongerThanItsPlatforms));

        Assert.Equal(
            (TrainRiskSite.Station, "Depot", "Yard", "Depot"),
            (risk.Site, risk.SitsAt.Id, risk.From?.Name, risk.To?.Name));
        Assert.Equal(["Long Freight"], risk.Trains.Select(train => train.Id));
        Assert.Equal(["depot", "p1"], risk.Tracks.Select(track => track.Id));
        Assert.Equal([new DesignRiskNumber("train length", Metres: 64), new DesignRiskNumber("station length", Metres: 32)], risk.Numbers);
    }

    [Fact]
    public void The_same_train_at_a_station_with_three_platforms_fits()
    {
        Assert.Empty(Of(DepotWithPlatforms(3), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_train_as_long_as_its_platforms_fits_though_their_curves_measure_a_hair_short()
    {
        Assert.Empty(Of(DepotWithPlatforms(3, pieceMetres: 15.999), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_train_of_locomotives_only_fits_at_a_station_with_no_platforms()
    {
        Assert.Empty(Of(DepotWithPlatforms(0, train: "L> <L"), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_two_headed_train_whose_rear_locomotive_sticks_out_past_the_platforms_fits()
    {
        Assert.Empty(Of(DepotWithPlatforms(2, train: "L> F F <L"), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_two_headed_train_with_a_wagon_past_the_platforms_is_longer_than_its_platforms()
    {
        Assert.Single(Of(DepotWithPlatforms(1, train: "L> F F <L"), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_two_headed_train_that_may_dock_driven_from_either_end_counts_its_wagons_from_the_end_that_leaves_more_out()
    {
        Assert.Single(Of(DepotWithPlatforms(2, train: "L> F F <L <L"), TrainRiskKind.LongerThanItsPlatforms));
    }

    [Fact]
    public void A_station_on_a_line_another_train_passes_through_is_a_train_station_on_a_through_line()
    {
        TrainRisk risk = Assert.Single(
            Of(OreLine(copperHillOnASiding: false), TrainRiskKind.TrainStationOnAThroughLine),
            risk => risk.SitsAt.Id == "Copper Hill");

        Assert.Equal((TrainRiskSite.Station, "Coal Mine", "Copper Hill"), (risk.Site, risk.From?.Name, risk.To?.Name));
        Assert.Equal(["Ore Run", "Through"], risk.Trains.Select(train => train.Id));
        Assert.Equal(["Through"], risk.HeldUp.Select(train => train.Id));
    }

    [Fact]
    public void A_station_on_a_siding_off_the_line_holds_no_train_up()
    {
        Assert.DoesNotContain(
            Of(OreLine(copperHillOnASiding: true), TrainRiskKind.TrainStationOnAThroughLine),
            risk => risk.SitsAt.Id == "Copper Hill");
    }

    [Fact]
    public void A_train_station_on_a_through_line_is_the_minor_kind_listed_last()
    {
        Assert.Equal(TrainRiskKind.TrainStationOnAThroughLine, TrainRiskKinds.Ranking.NotChecked<TrainRisk>(string.Empty).Kinds[^1].Kind);
        Assert.Equal(
            (TrainRiskOrder.WorksBadly, TrainRiskOrder.Minor),
            (TrainRiskKinds.Of(TrainRiskKind.LongerThanItsPlatforms).Order, TrainRiskKinds.Of(TrainRiskKind.TrainStationOnAThroughLine).Order));
    }

    private static RailLayout DepotWithPlatforms(int platforms, double pieceMetres = 16, string train = "L> F F F")
    {
        string[] platformTracks = [.. Enumerable.Range(1, platforms).Select(platform => $"p{platform}")];
        RailLayoutBuilder builder = new RailLayoutBuilder().Track("depot", pieceMetres);
        foreach (string platform in platformTracks)
        {
            builder.Track(platform, pieceMetres);
        }

        return builder.Track("east").Track("yard").Track("west")
            .Line(["depot", .. platformTracks, "east", "yard", "west"]).Join("west", 1, "depot", 0)
            .Station("Depot", "depot", [.. platformTracks.Select(track => (track, PlatformKind.Freight, track))])
            .Station("Yard", "yard")
            .Train("Long Freight", train, "Yard", "Depot")
            .Build();
    }

    private static RailLayout OreLine(bool copperHillOnASiding)
    {
        RailLayoutBuilder builder = new RailLayoutBuilder()
            .Track("a").Track("east").Track("b").Track("west").Track("siding", 250)
            .Line("a", "east", "b", "west").Join("west", 1, "a", 0)
            .Join("west", 1, "siding", 0).Join("siding", 1, "east", 0)
            .Station("Copper Hill", copperHillOnASiding ? "siding" : "a")
            .Station("Coal Mine", "b").Station("Iron Works", "east")
            .Train("Ore Run", "L> F", "Coal Mine", "Copper Hill")
            .Train("Through", "L> F", "Coal Mine", "Iron Works");
        return builder.Build();
    }

    private static IEnumerable<TrainRisk> Of(RailLayout layout, TrainRiskKind kind) =>
        TrainRisks.Find(layout).Risks.Where(risk => risk.Kind == kind);
}
