using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestRails;
using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

public class RailsTests
{
    [Fact]
    public void The_rails_answer_every_track_of_the_snapshot()
    {
        Wire.RailsResult rails = RailsOf(Document);

        Assert.True(rails.HoldsRails);
        Assert.Equal(4, rails.Tracks.Count);
    }

    [Fact]
    public void The_stored_rails_result_holds_no_shapes_the_map_works_out_from_the_snapshot()
    {
        using JsonDocument stored = JsonDocument.Parse(RailsOf(WithSwitchAndBufferStop()).ToJson());
        static IEnumerable<string> NamesOf(JsonElement element) => element.EnumerateObject().Select(property => property.Name);

        Assert.Equal(
            ["holdsRails", "railDesignRisks", "switches", "tracks", "trainRisks", "trains", "version"],
            NamesOf(stored.RootElement).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["block", "blockColour", "id", "pathBlock"],
            NamesOf(stored.RootElement.GetProperty("tracks")[0]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_that_it_does_not_hold_the_rails()
    {
        Wire.RailsResult rails = RailsOf(Document with { Rails = null });

        Assert.False(rails.HoldsRails);
        Assert.Empty(rails.Tracks);
    }

    [Fact]
    public void Tracks_joined_without_a_signal_between_them_are_in_the_same_block()
    {
        Wire.RailsResult rails = RailsOf(Document);

        Assert.All(rails.Tracks, track => Assert.Equal(0, track.Block));
        Assert.All(rails.Tracks, track => Assert.False(track.PathBlock));
    }

    [Fact]
    public void Each_track_is_answered_with_its_block()
    {
        Wire.RailsResult rails = RailsOf(WithSignal(SignalKind.Block));

        Assert.Equal([("approach", 0), ("beyond", 1)], rails.Tracks.Select(track => (track.Id, track.Block)).Order());
    }

    [Fact]
    public void Tracks_of_blocks_that_meet_are_answered_in_different_colours()
    {
        Wire.RailsResult rails = RailsOf(WithSignal(SignalKind.Block));

        Assert.Equal([("approach", 0), ("beyond", 1)], rails.Tracks.Select(track => (track.Id, track.BlockColour)).Order());
    }

    [Fact]
    public void A_track_in_a_block_a_path_signal_leads_into_is_answered_as_in_a_path_block()
    {
        Wire.RailsResult rails = RailsOf(WithSignal(SignalKind.Path));

        Assert.Equal([("approach", false), ("beyond", true)], rails.Tracks.Select(track => (track.Id, track.PathBlock)).Order());
    }

    [Fact]
    public void A_switch_is_answered_where_it_stands_with_the_tracks_it_leads_to()
    {
        Wire.SwitchResult junction = Assert.Single(RailsOf(WithSwitchAndBufferStop()).Switches);

        Assert.Equal((50, 0, 2), (junction.At.X, junction.At.Y, junction.Tracks));
    }

    [Fact]
    public void A_train_is_answered_with_its_vehicles_in_order_its_length_and_whether_it_is_two_headed()
    {
        Wire.TrainResult train = Assert.Single(RailsOf(WithTrain()).Trains);

        Assert.Equal(("Coal Express", 48, true), (train.Name, train.Length, train.TwoHeaded));
        Assert.Equal(
            [(Wire.CarKind.Locomotive, false), (Wire.CarKind.FreightWagon, false), (Wire.CarKind.Locomotive, true)],
            train.Cars.Select(car => (car.Kind, car.FacesBackwards)));
    }

    [Fact]
    public void A_train_is_answered_with_its_timetable_stops_at_their_train_stations()
    {
        Wire.TrainResult train = Assert.Single(RailsOf(WithTrain()).Trains);

        Assert.Equal([("north", "Copper Hill"), ("south", "Coal Mine")], train.Stops.Select(stop => (stop!.Station, stop.Name)));
    }

    [Fact]
    public void A_train_is_answered_with_every_stop_of_its_timetable_a_train_station_no_longer_built_as_none()
    {
        SnapshotDocument document = WithTrain();
        document = document with { Rails = document.Rails! with { Stations = [.. document.Rails.Stations!.Where(station => station.Name == "Copper Hill")] } };

        Wire.TrainResult train = Assert.Single(RailsOf(document).Trains);

        Assert.Equal(["Copper Hill", null], train.Stops.Select(stop => stop?.Name));
        Assert.All(train.UnpredictableLegs, leg => Assert.Equal(Wire.LegProblem.NoTrainStation, leg.Why));
        Assert.Equal(2, train.UnpredictableLegs.Count);
    }

    [Fact]
    public void A_train_is_answered_with_each_predicted_leg_its_tracks_and_blocks_in_order()
    {
        Wire.RailsResult rails = RailsOf(WithTrain());
        Wire.LegResult leg = Assert.Single(Assert.Single(rails.Trains).Legs);

        Assert.Equal(("north", "Coal Mine"), (leg.From.Station, leg.To.Name));
        Assert.Equal(["north", "south"], leg.Tracks);
        Assert.Equal(
            [rails.Tracks.Single(track => track.Id == "north").Block, rails.Tracks.Single(track => track.Id == "south").Block],
            leg.Blocks);
    }

    [Fact]
    public void A_train_is_answered_with_the_length_of_each_leg_to_a_tenth_of_a_metre()
    {
        SnapshotDocument document = WithTrain(southMetres: 20.26);

        TrainResponse train = Assert.Single(RailsResponse.From(RailsOf(document)).Trains);

        Assert.Equal(36.3, Assert.Single(train.Legs).LengthMetres);
    }

    [Fact]
    public void A_train_is_answered_with_the_legs_it_has_no_route_for_and_why()
    {
        Wire.UnpredictableLegResult leg = Assert.Single(Assert.Single(RailsOf(WithTrain()).Trains).UnpredictableLegs);

        Assert.Equal(("Coal Mine", "Copper Hill", Wire.LegProblem.NoWay), (leg.From?.Name, leg.To?.Name, leg.Why));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_is_answered_with_which_of_the_train_risks_are_its_own()
    {
        RailsResponse rails = RailsResponse.From(RailsOf(WithTrain()));

        TrainRiskResponse risk = Assert.Single(Assert.Single(rails.Trains).RiskIndexes.Select(index => rails.TrainRisks[index]), risk => risk.Kind == Wire.TrainRiskKind.NoPath);
        Assert.Equal(
            ("Coal Mine", "Copper Hill", Wire.TrainRiskSite.Station, "north"),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt));
        Assert.Equal(["train"], risk.Trains);
        Assert.Equal(["north"], risk.Tracks);
        Assert.Equal((0, 0), (risk.Position?.X, risk.Position?.Y));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_is_stored_with_which_of_the_train_risks_are_its_own_and_their_count()
    {
        Wire.RailsResult rails = RailsOf(WithTrain());
        Wire.TrainResult train = Assert.Single(rails.Trains);

        Assert.NotEmpty(train.RiskIndexes);
        Assert.Equal(
            [.. rails.TrainRisks.Risks.Select((risk, index) => (risk, index)).Where(entry => entry.risk.Trains.Contains("train")).Select(entry => entry.index)],
            train.RiskIndexes);
        Assert.Equal(train.RiskIndexes.Count, train.RiskCount);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void Every_train_risk_kind_is_stored_checked_in_order_with_its_title_source_and_count()
    {
        RiskReportResult<Wire.TrainRiskKind, Wire.TrainRiskOrder, Wire.TrainRiskResult> report = RailsOf(WithTrain()).TrainRisks;

        Assert.Null(report.NotCheckedBecause);
        Assert.Equal(
            [Wire.TrainRiskKind.NoPath, Wire.TrainRiskKind.StationUnreachableWithSignals, Wire.TrainRiskKind.InvalidLocomotivePlacement],
            report.Kinds.Take(3).Select(kind => kind.Kind));
        Assert.All(report.Kinds.Take(3), kind => Assert.Equal(Wire.TrainRiskOrder.TrainErrors, kind.Order));
        Assert.Equal(report.Kinds.Select(kind => kind.Order).Order(), report.Kinds.Select(kind => kind.Order));
        Assert.Equal(Enum.GetValues<TrainRiskKind>().Length, report.Kinds.Count);
        Assert.Equal(
            ("No path", "The game's train error (Satisfactory Wiki, Electric Locomotive: Automation)", "https://satisfactory.wiki.gg/wiki/Electric_Locomotive#Automation", 1),
            (report.Kinds[0].Title, report.Kinds[0].Source, report.Kinds[0].SourceUrl, report.Kinds[0].Count));
        Assert.Equal(["train"], Assert.Single(report.Risks, risk => risk.Kind == Wire.TrainRiskKind.NoPath).Trains);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_snapshot_of_rails_read_before_trains_were_stores_the_train_risks_not_checked_with_why()
    {
        RiskReportResult<Wire.TrainRiskKind, Wire.TrainRiskOrder, Wire.TrainRiskResult> report =
            RailsOf(Document with { Rails = WithTrain().Rails! with { Trains = null } }).TrainRisks;

        Assert.Equal("The snapshot was read before trains were read: import the save again to check this.", report.NotCheckedBecause);
        Assert.Empty(report.Risks);
        Assert.Equal(Enum.GetValues<TrainRiskKind>().Length, report.Kinds.Count);
        Assert.All(report.Kinds, kind => Assert.Equal(0, kind.Count));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_snapshot_from_before_rails_were_read_stores_the_train_risks_not_checked_because_it_holds_no_rails()
    {
        Assert.Equal(
            "The snapshot doesn't hold the rails: import the save again to check this.",
            RailsOf(Document with { Rails = null }).TrainRisks.NotCheckedBecause);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void The_rails_answer_copies_the_stored_train_risk_kinds()
    {
        Wire.RailsResult stored = RailsOf(WithTrain());
        RiskKindDocument<Wire.TrainRiskKind, Wire.TrainRiskOrder> kind = stored.TrainRisks.Kinds[0] with { Title = "A title stored long ago", Count = 7 };

        RailsResponse answer = RailsResponse.From(stored with { TrainRisks = stored.TrainRisks with { Kinds = [kind] } });

        RiskKindResponse<Wire.TrainRiskKind, Wire.TrainRiskOrder> answered = Assert.Single(answer.TrainRiskKinds);
        Assert.Equal(
            (kind.Kind, kind.Title, kind.Summary, kind.Source, kind.SourceUrl, kind.Order, 7),
            (answered.Kind, answered.Title, answered.Summary, answered.Source, answered.SourceUrl, answered.Order, answered.Count));
        Assert.Null(answer.TrainRisksNotCheckedBecause);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void The_rails_answer_says_why_the_train_risks_were_not_checked()
    {
        RailsResponse answer = RailsResponse.From(RailsOf(Document with { Rails = WithTrain().Rails! with { Trains = null } }));

        Assert.Equal("The snapshot was read before trains were read: import the save again to check this.", answer.TrainRisksNotCheckedBecause);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_risk_where_a_train_does_not_fit_is_stored_with_where_its_train_stands_and_where_its_tail_stays()
    {
        Wire.TrainRiskResult risk = Assert.Single(RailsOf(WithPassingLane()).TrainRisks.Risks, risk => risk.Kind == Wire.TrainRiskKind.DoesNotFitInPassingLane);

        Wire.TrainStandingResult? standing = risk.Standing;
        Assert.Equal(("into the lane", 40.0), (standing?.Signal, standing?.Room));
        Assert.Equal([new Wire.TrackSpanResult("lane", 0, 40)], standing?.Stands);
        Assert.Equal([new Wire.TrackSpanResult("west", 76, 100)], standing?.Tail);
        Assert.Equal(["car 0", "car 1", "car 2", "car 3"], standing?.Cars.Select(car => car.Id));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_risk_is_answered_with_where_its_train_stands()
    {
        TrainRiskResponse risk = Assert.Single(RailsResponse.From(RailsOf(WithPassingLane())).TrainRisks, risk => risk.Kind == Wire.TrainRiskKind.DoesNotFitInPassingLane);

        Assert.Equal((Wire.TrainRiskSite.Signal, "into the lane"), (risk.Site, risk.SitsAt));
        Assert.Equal(("into the lane", 40.0, "lane"), (risk.Standing?.Signal, risk.Standing?.Room, risk.Standing?.Stands.Single().Track));
    }

    [Fact]
    public void A_snapshot_of_rails_read_before_trains_were_answers_no_trains()
    {
        Assert.Empty(RailsOf(Document with { Rails = WithTrain().Rails! with { Trains = null } }).Trains);
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_no_trains()
    {
        Assert.Empty(RailsOf(Document with { Rails = null }).Trains);
    }

    private static SnapshotDocument WithPassingLane()
    {
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        static TrackEnd End(string track, int end) => new(BuildableId.Of(track), end);
        static TrackJoin Join(string from, string into) => new(End(from, 1), End(into, 0));
        static Signal SignalBetween(string id, string from, string into) => new(BuildableId.Of(id), SignalKind.Block, [End(from, 1)], [End(into, 0)], IsTwoWay: false);
        SavedRails rails = new(
            [Straight("a", 0, 100), Straight("west", 100, 200), Straight("lane", 200, 240), Straight("other side", 200, 260), Straight("east", 260, 360), Straight("b", 360, 460), Straight("back", 460, 560)],
            [Join("a", "west"), Join("west", "lane"), Join("west", "other side"), Join("lane", "east"), Join("other side", "east"), Join("east", "b"), Join("b", "back"), Join("back", "a")])
        {
            Signals = [SignalBetween("into the lane", "west", "lane"), SignalBetween("out of the lane", "lane", "east")],
            Stations =
            [
                new TrainStation(BuildableId.Of("a"), "Copper Hill", BuildableId.Of("a"), dockedTravellingEast, []) { Identifier = BuildableId.Of("a identifier") },
                new TrainStation(BuildableId.Of("b"), "Coal Mine", BuildableId.Of("b"), dockedTravellingEast, []) { Identifier = BuildableId.Of("b identifier") },
            ],
            Trains =
            [
                new Train(
                    BuildableId.Of("train"),
                    "Coal Express",
                    [.. Enumerable.Range(0, 4).Select(place => new Car(BuildableId.Of($"car {place}"), place == 0 ? CarKind.Locomotive : CarKind.FreightWagon, FacesBackwards: false))],
                    [BuildableId.Of("a identifier"), BuildableId.Of("b identifier")]),
            ],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }
}
