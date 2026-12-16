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
    private static readonly string StationTrack = Id("Build_RailroadTrackIntegrated_C_2147427751");

    [Fact]
    public void The_rails_answer_every_track_of_the_snapshot()
    {
        Wire.RailsResult rails = RailsOf(Document);

        Assert.True(rails.HoldsRails);
        Assert.Equal(4, rails.Tracks.Count);
    }

    [Fact]
    public void A_track_s_curve_is_answered_in_metres()
    {
        Wire.TrackResult track = RailsOf(Document).Tracks.Single(track => track.Id == StationTrack);

        Assert.Equal((2535, -1908), (Math.Round(track.Curve[0].Location.X), Math.Round(track.Curve[0].Location.Y)));
    }

    [Fact]
    public void A_track_is_answered_with_its_length()
    {
        Wire.TrackResult track = RailsOf(Document).Tracks.Single(track => track.Id == StationTrack);

        Assert.Equal(16, track.LengthMetres, 1);
    }

    [Fact]
    public void Tracks_joined_to_each_other_are_on_the_same_rail_network()
    {
        Assert.All(RailsOf(Document).Tracks, track => Assert.Equal(0, track.RailNetwork));
    }

    [Fact]
    public void Each_train_station_on_its_own_is_a_rail_network_of_its_own()
    {
        Wire.RailsResult rails = RailsOf(PipeTestWorld.Document);

        Assert.Equal([0, 0, 1, 1, 2, 2], rails.Tracks.Select(track => track.RailNetwork).Order());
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
    public void A_signal_is_answered_with_its_kind_where_it_stands_and_the_way_it_faces()
    {
        Wire.SignalResult signal = Assert.Single(RailsOf(WithSignal(SignalKind.Path, twoWay: true)).Signals);

        Assert.Equal(("signal", Wire.SignalKind.Path, true), (signal.Id, signal.Kind, signal.TwoWay));
        Assert.Equal((50, 0), (signal.At.X, signal.At.Y));
        Assert.Equal((1, 0), (signal.Towards.X, signal.Towards.Y));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_answers_no_signals()
    {
        Assert.Empty(RailsOf(Document with { Rails = null }).Signals);
    }

    [Fact]
    public void A_train_station_is_answered_with_its_name_and_where_its_track_runs_in_metres()
    {
        Wire.StationResult station = Assert.Single(RailsOf(Document).Stations);

        Assert.Equal(("Skövde", 2567, -1908), (station.Name, Math.Round(station.From.X), Math.Round(station.From.Y)));
        Assert.Equal(16, Math.Abs(station.To.X - station.From.X), 1);
    }

    [Fact]
    public void A_train_station_is_answered_with_its_platforms_in_their_row_with_their_kind()
    {
        Wire.StationResult station = Assert.Single(RailsOf(Document).Stations);

        Assert.Equal([Wire.PlatformKind.Fluid, Wire.PlatformKind.Freight, Wire.PlatformKind.Freight], station.Platforms.Select(platform => platform.Kind));
    }

    [Fact]
    public void A_platform_built_the_other_way_round_to_its_station_is_answered_as_turned_round()
    {
        Wire.StationResult station = Assert.Single(RailsOf(Document).Stations);

        Assert.Equal([true, false, false], station.Platforms.Select(platform => platform.TurnedRound));
    }

    [Fact]
    public void A_snapshot_of_rails_read_before_stations_were_answers_no_stations()
    {
        SnapshotDocument document = Document with { Rails = Document.Rails! with { Stations = null, BufferStops = null } };

        Assert.Equal((0, 0), (RailsOf(document).Stations.Count, RailsOf(document).BufferStops.Count));
    }

    [Fact]
    public void A_switch_is_answered_where_it_stands_with_the_tracks_it_leads_to()
    {
        Wire.SwitchResult junction = Assert.Single(RailsOf(WithSwitchAndBufferStop()).Switches);

        Assert.Equal((50, 0, 2), (junction.At.X, junction.At.Y, junction.Tracks));
    }

    [Fact]
    public void A_buffer_stop_is_answered_at_the_track_end_it_closes_facing_out_of_the_track()
    {
        Wire.BufferStopResult stop = Assert.Single(RailsOf(WithSwitchAndBufferStop()).BufferStops);

        Assert.Equal(("stop", 150, 0, 1, 0), (stop.Id, stop.At.X, stop.At.Y, stop.Towards.X, stop.Towards.Y));
    }

    [Fact]
    public void A_train_is_answered_with_its_vehicles_in_order_its_length_and_whether_it_is_two_headed()
    {
        Wire.TrainResult train = Assert.Single(RailsOf(WithTrain()).Trains);

        Assert.Equal(("Coal Express", 48, true), (train.Name, train.Length, train.TwoHeaded));
        Assert.Equal(
            [(Wire.VehicleKind.Locomotive, false), (Wire.VehicleKind.FreightWagon, false), (Wire.VehicleKind.Locomotive, true)],
            train.Vehicles.Select(vehicle => (vehicle.Kind, vehicle.FacesBackwards)));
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
    public void A_train_is_answered_with_the_legs_it_has_no_route_for_and_why()
    {
        Wire.UnpredictableLegResult leg = Assert.Single(Assert.Single(RailsOf(WithTrain()).Trains).UnpredictableLegs);

        Assert.Equal(("Coal Mine", "Copper Hill", Wire.LegProblem.NoWay), (leg.From?.Name, leg.To?.Name, leg.Why));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_is_answered_with_its_risks_and_their_count()
    {
        TrainResponse train = Assert.Single(RailsResponse.From(RailsOf(WithTrain())).Trains);

        TrainRiskResponse risk = Assert.Single(train.Risks, risk => risk.Kind == Wire.TrainRiskKind.NoPath);
        Assert.Equal(
            ("Coal Mine", "Copper Hill", Wire.TrainRiskSite.Station, "north", train.Risks.Count),
            (risk.From?.Name, risk.To?.Name, risk.Site, risk.SitsAt, train.RiskCount));
        Assert.Equal(["train"], risk.Trains);
        Assert.Equal(["north"], risk.Tracks);
        Assert.Equal((0, 0), (risk.Position?.X, risk.Position?.Y));
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void Every_train_risk_kind_is_stored_checked_in_order_with_its_title_source_and_count()
    {
        Wire.RailRiskReportResult<Wire.TrainRiskKind, Wire.TrainRiskOrder, Wire.TrainRiskResult> report = RailsOf(WithTrain()).TrainRisks;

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
        Wire.RailRiskReportResult<Wire.TrainRiskKind, Wire.TrainRiskOrder, Wire.TrainRiskResult> report =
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
        Wire.RailRiskKindDocument<Wire.TrainRiskKind, Wire.TrainRiskOrder> kind = stored.TrainRisks.Kinds[0] with { Title = "A title stored long ago", Count = 7 };

        RailsResponse answer = RailsResponse.From(stored with { TrainRisks = stored.TrainRisks with { Kinds = [kind] } });

        RailRiskKindResponse<Wire.TrainRiskKind, Wire.TrainRiskOrder> answered = Assert.Single(answer.TrainRiskKinds);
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
    public void A_train_is_answered_with_where_it_stands_after_each_path_block_and_where_its_tail_stays()
    {
        Wire.TrainResult train = Assert.Single(RailsOf(WithJunction()).Trains);

        Wire.TrainStandingResult standing = Assert.Single(train.AfterPathBlocks);
        Assert.Equal(("out of junction", 40), (standing.Signal, standing.Room));
        Assert.Equal([new Wire.TrackSpanResult("after", 0, 40)], standing.Stands);
        Assert.Equal([new Wire.TrackSpanResult("junction", 0, 20), new Wire.TrackSpanResult("a", 96, 100)], standing.Tail);
    }

    [Fact]
    [Trait("Rule", "BR-A27")]
    public void A_train_is_answered_with_where_it_stands_in_each_passing_lane_and_where_its_tail_stays()
    {
        Wire.TrainResult train = Assert.Single(RailsOf(WithPassingLane()).Trains);

        Wire.TrainStandingResult standing = Assert.Single(train.InPassingLanes);
        Assert.Equal(("into the lane", 40), (standing.Signal, standing.Room));
        Assert.Equal([new Wire.TrackSpanResult("lane", 0, 40)], standing.Stands);
        Assert.Equal([new Wire.TrackSpanResult("west", 76, 100)], standing.Tail);
        Assert.Equal(["vehicle 0", "vehicle 1", "vehicle 2", "vehicle 3"], standing.Vehicles.Select(vehicle => vehicle.Id));
        TrainRiskResponse risk = Assert.Single(Assert.Single(RailsResponse.From(RailsOf(WithPassingLane())).Trains).Risks, risk => risk.Kind == Wire.TrainRiskKind.DoesNotFitInPassingLane);
        Assert.Equal((Wire.TrainRiskSite.Signal, "into the lane"), (risk.Site, risk.SitsAt));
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

    private static SnapshotDocument WithTrain()
    {
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        SavedRails rails = new(
            [Straight("north", 0, 16), Straight("south", 16, 32)],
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
                        new Vehicle(BuildableId.Of("front"), VehicleKind.Locomotive, FacesBackwards: false),
                        new Vehicle(BuildableId.Of("wagon"), VehicleKind.FreightWagon, FacesBackwards: false),
                        new Vehicle(BuildableId.Of("back"), VehicleKind.Locomotive, FacesBackwards: true),
                    ],
                    [BuildableId.Of("north identifier"), BuildableId.Of("south identifier")]),
            ],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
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
                    [.. Enumerable.Range(0, 4).Select(place => new Vehicle(BuildableId.Of($"vehicle {place}"), place == 0 ? VehicleKind.Locomotive : VehicleKind.FreightWagon, FacesBackwards: false))],
                    [BuildableId.Of("a identifier"), BuildableId.Of("b identifier")]),
            ],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }

    private static SnapshotDocument WithJunction()
    {
        PointInMetres dockedTravellingEast = new(-1, 0, 0);
        static TrackEnd End(string track, int end) => new(BuildableId.Of(track), end);
        static Signal SignalBetween(string id, SignalKind kind, string from, string into) => new(BuildableId.Of(id), kind, [End(from, 1)], [End(into, 0)], IsTwoWay: false);
        SavedRails rails = new(
            [Straight("a", 0, 100), Straight("junction", 100, 120), Straight("after", 120, 160), Straight("b", 160, 260)],
            [new TrackJoin(End("a", 1), End("junction", 0)), new TrackJoin(End("junction", 1), End("after", 0)), new TrackJoin(End("after", 1), End("b", 0))])
        {
            Signals =
            [
                SignalBetween("into junction", SignalKind.Path, "a", "junction"),
                SignalBetween("out of junction", SignalKind.Block, "junction", "after"),
                SignalBetween("on", SignalKind.Block, "after", "b"),
            ],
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
                    [.. Enumerable.Range(0, 4).Select(place => new Vehicle(BuildableId.Of($"vehicle {place}"), place == 0 ? VehicleKind.Locomotive : VehicleKind.FreightWagon, FacesBackwards: false))],
                    [BuildableId.Of("a identifier"), BuildableId.Of("b identifier")]),
            ],
        };
        return SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson());
    }

    private static SnapshotDocument WithSwitchAndBufferStop()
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

    private static SavedTrack Branching(string id, double fromMetres, double toMetres, double asideMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, asideMetres * 100, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, asideMetres * 100, 0), along, along)]);
    }

    private static SavedTrack Straight(string id, double fromMetres, double toMetres)
    {
        SavedPosition along = new((toMetres - fromMetres) * 100, 0, 0);
        return new SavedTrack(BuildableId.Of(id), [new(new(fromMetres * 100, 0, 0), along, along), new(new(toMetres * 100, 0, 0), along, along)]);
    }

    private static SnapshotDocument WithSignal(SignalKind kind, bool twoWay = false)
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
