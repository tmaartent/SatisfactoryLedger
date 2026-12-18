using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using static SatisfactoryLedger.World.Tests.TestRails;
using static SatisfactoryLedger.World.Tests.TestWorldSnapshot;

namespace SatisfactoryLedger.World.Tests;

public class WorldMapTests
{
    private static readonly WorldMapResponse Map = MapOf(Document);

    private static readonly string StationTrack = Id("Build_RailroadTrackIntegrated_C_2147427751");

    [Fact]
    public void Every_machine_is_on_the_map_where_it_stands()
    {
        MapMachine smelterA = Assert.Single(Map.Machines, machine => machine.Id == SmelterA);

        Assert.Equal(5, Map.Machines.Count);
        Assert.Equal(Document.Buildables.Single(buildable => buildable.Id == SmelterA).Position, smelterA.Position);
        Assert.Equal(("Build_SmelterMk1_C", "Recipe_IngotIron_C"), (smelterA.ClassName, smelterA.Recipe));
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_generator_is_a_consumer_that_says_it_is_a_generator()
    {
        WorldMapResponse map = MapOf(WithGenerators);

        Assert.True(Assert.Single(map.Consumers, consumer => consumer.Id == NuclearPlant).IsGenerator);
        Assert.DoesNotContain(map.Consumers, consumer => consumer.ClassName == "Build_ResourceSink_C" && consumer.IsGenerator);
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_miner_shows_the_resource_and_the_purity_of_its_node()
    {
        MapProvider miner = Assert.Single(Map.Providers, provider => provider.Id == Miner);

        Assert.Equal(("Desc_OreIron_C", "BP_ResourceNode35", "normal"), (miner.Resource, miner.Node, miner.Purity));
    }

    [Fact]
    public void A_water_extractor_shows_water_and_no_purity()
    {
        MapProvider extractor = Assert.Single(Map.Providers, provider => provider.Id == WaterExtractor);

        Assert.Equal(("Desc_Water_C", (string?)null), (extractor.Resource, extractor.Purity));
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_station_is_on_the_map_as_a_provider_without_a_resource()
    {
        MapProvider port = Assert.Single(Map.Providers, provider => provider.Id == Id("Build_DroneStation_C_2147399058"));

        Assert.Null(port.Resource);
    }

    [Fact]
    public void A_belt_is_on_the_map_with_its_curve_as_built()
    {
        MapConveyor belt = Assert.Single(Map.Conveyors, conveyor => conveyor.Id == Id("Build_ConveyorBeltMk1_C_2147303056"));

        Assert.Equal((MapConveyorKind.Belt, 8), (belt.Kind, belt.Curve.Count));
    }

    [Fact]
    public void A_pipe_is_on_the_map_as_a_pipe()
    {
        MapConveyor pipe = Assert.Single(Map.Conveyors, conveyor => conveyor.Id == Id("Build_PipelineMK2_NoIndicator_C_2147257019"));

        Assert.Equal(MapConveyorKind.Pipe, pipe.Kind);
    }

    [Fact]
    public void A_pipe_shows_the_fluid_in_it_in_cubic_metres()
    {
        MapConveyor pipe = Assert.Single(Map.Conveyors, conveyor => conveyor.Id == Id("Build_Pipeline_C_2147257932"));

        Assert.Equal(92.66m, pipe.Contents!["Desc_Water_C"], 2);
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_pipe_the_water_extractor_feeds_is_within_head_lift_with_the_metres_to_spare_under_the_design()
    {
        MapConveyor pipe = Assert.Single(Map.Conveyors, conveyor => conveyor.Id == Id("Build_Pipeline_C_2147257932"));

        double extractorDesignLiftMetres = 10;
        double climbAboveItsEndAtTheExtractorMetres = 4.3;
        Assert.Equal(HeadLiftStatus.WithinHeadLift, pipe.HeadLift!.Status);
        Assert.Equal(extractorDesignLiftMetres - climbAboveItsEndAtTheExtractorMetres, pipe.HeadLift.Metres, 1);
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_pipe_of_a_network_carrying_gas_has_no_head_lift()
    {
        CatalogCopy waterAsGas = TestWorldSnapshot.Catalog with
        {
            Items = [.. TestWorldSnapshot.Catalog.Items.Select(item => item.Id == "Desc_Water_C" ? item with { IsGas = true } : item)],
        };

        WorldMapResponse map = MapOf(Stored(waterAsGas));

        Assert.Null(Assert.Single(map.Conveyors, conveyor => conveyor.Id == Id("Build_Pipeline_C_2147257932")).HeadLift);
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_pipe_a_machine_feeds_has_head_lift_while_its_recipe_makes_a_fluid()
    {
        Assert.All(PipesFedBy(WithGenerators, TurbofuelPackager), pipe => Assert.NotNull(pipe.HeadLift));
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_machine_whose_recipe_makes_no_fluid_lifts_nothing_into_the_pipe_on_its_fluid_port()
    {
        SnapshotDocument packagingWater = WithGenerators with
        {
            Buildables = [.. WithGenerators.Buildables.Select(buildable => buildable.Id == TurbofuelPackager ? buildable with { Recipe = PackagedWater.Id } : buildable)],
        };

        Assert.All(PipesFedBy(packagingWater, TurbofuelPackager), pipe => Assert.Null(pipe.HeadLift));
    }

    [Fact]
    public void Every_track_is_on_the_map_with_its_curve_in_metres()
    {
        MapTrack track = Assert.Single(Map.Rails.Tracks, track => track.Id == StationTrack);

        Assert.Equal(4, Map.Rails.Tracks.Count);
        Assert.Equal((2535, -1908), (Math.Round(track.Curve[0].Location.X), Math.Round(track.Curve[0].Location.Y)));
    }

    [Fact]
    public void A_track_is_on_the_map_with_its_length()
    {
        MapTrack track = Assert.Single(Map.Rails.Tracks, track => track.Id == StationTrack);

        Assert.Equal(16, track.LengthMetres, 1);
    }

    [Fact]
    public void Tracks_joined_to_each_other_are_on_the_same_rail_network()
    {
        Assert.All(Map.Rails.Tracks, track => Assert.Equal(0, track.RailNetwork));
    }

    [Fact]
    public void Each_train_station_on_its_own_is_a_rail_network_of_its_own()
    {
        WorldMapResponse map = MapOf(PipeTestWorld.Document);

        Assert.Equal([0, 0, 1, 1, 2, 2], map.Rails.Tracks.Select(track => track.RailNetwork).Order());
    }

    [Fact]
    public void A_rail_network_no_train_stops_on_is_unused()
    {
        Assert.All(MapOf(WithSignal(SignalKind.Block)).Rails.Tracks, track => Assert.True(track.Unused));
    }

    [Fact]
    public void A_rail_network_a_train_stops_on_is_in_use()
    {
        Assert.All(MapOf(WithTrain()).Rails.Tracks, track => Assert.False(track.Unused));
    }

    [Fact]
    public void A_spare_piece_of_track_is_not_on_the_map()
    {
        SavedRails rails = new([Straight("main", 0, 100), Straight("spare", 20, 40)], []);

        WorldMapResponse map = MapOf(SnapshotDocument.FromJson((Document with { Rails = SavedRailLayout.From(rails) }).ToJson()));

        Assert.Equal(["main"], map.Rails.Tracks.Select(track => track.Id));
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_has_no_rails_on_the_map()
    {
        WorldMapResponse map = MapOf(Document with { Rails = null });

        Assert.Equal((0, 0, 0, 0), (map.Rails.Tracks.Count, map.Rails.Signals.Count, map.Rails.Stations.Count, map.Rails.BufferStops.Count));
    }

    [Fact]
    public void A_signal_is_on_the_map_with_its_kind_where_it_stands_and_the_way_it_faces()
    {
        SignalResponse signal = Assert.Single(MapOf(WithSignal(SignalKind.Path, twoWay: true)).Rails.Signals);

        Assert.Equal(("signal", SignalKind.Path, true), (signal.Id, signal.Kind, signal.TwoWay));
        Assert.Equal((50, 0), (signal.At.X, signal.At.Y));
        Assert.Equal((1, 0), (signal.Towards.X, signal.Towards.Y));
    }

    [Fact]
    public void A_train_station_is_on_the_map_with_its_name_and_where_its_track_runs_in_metres()
    {
        StationResponse station = Assert.Single(Map.Rails.Stations);

        Assert.Equal(("Skövde", 2567, -1908), (station.Name, Math.Round(station.From.X), Math.Round(station.From.Y)));
        Assert.Equal(16, Math.Abs(station.To.X - station.From.X), 1);
    }

    [Fact]
    public void A_train_station_is_on_the_map_with_its_platforms_in_their_row_with_their_kind()
    {
        StationResponse station = Assert.Single(Map.Rails.Stations);

        Assert.Equal([PlatformKind.Fluid, PlatformKind.Freight, PlatformKind.Freight], station.Platforms.Select(platform => platform.Kind));
    }

    [Fact]
    public void A_platform_built_the_other_way_round_to_its_station_is_on_the_map_as_turned_round()
    {
        StationResponse station = Assert.Single(Map.Rails.Stations);

        Assert.Equal([true, false, false], station.Platforms.Select(platform => platform.TurnedRound));
    }

    [Fact]
    public void A_train_station_is_on_the_map_as_a_building_of_its_class_standing_on_the_middle_of_its_track_in_metres()
    {
        StationResponse station = Assert.Single(Map.Rails.Stations);

        Assert.Equal(("Build_TrainStation_C", 2575, -1908, 41, 180), (
            station.Building!.ClassName,
            Math.Round(station.Building.Position.X),
            Math.Round(station.Building.Position.Y),
            Math.Round(station.Building.Position.Z),
            station.Building.Yaw));
    }

    [Fact]
    public void A_platform_is_on_the_map_as_a_building_placed_and_turned_as_the_save_has_it_in_metres()
    {
        List<MapBuilding> buildings = [
            .. Map.Providers.Select(provider => new MapBuilding(provider.Id, provider.ClassName, provider.Position, provider.Yaw, null, false)),
            .. Map.Consumers,
        ];

        Assert.All(Assert.Single(Map.Rails.Stations).Platforms, platform =>
        {
            MapBuilding saved = Assert.Single(buildings, building => building.Id == platform.Id);
            Assert.Equal((saved.ClassName, saved.Yaw), (platform.Building!.ClassName, platform.Building.Yaw));
            Assert.Equal(saved.Position.X / 100, platform.Building.Position.X, 2);
            Assert.Equal(saved.Position.Y / 100, platform.Building.Position.Y, 2);
            Assert.Equal(saved.Position.Z / 100, platform.Building.Position.Z, 2);
        });
    }

    [Fact]
    public void The_map_has_the_footprint_of_a_train_stations_class()
    {
        Assert.Contains(Map.Footprints, footprint => footprint.Id == "Build_TrainStation_C");
    }

    [Fact]
    public void A_train_station_read_before_its_class_was_is_on_the_map_without_a_building()
    {
        WorldMapResponse map = MapOf(Document with
        {
            Rails = Document.Rails! with { Stations = [.. Document.Rails.Stations!.Select(station => station with { ClassName = null })] },
        });

        Assert.Null(Assert.Single(map.Rails.Stations).Building);
    }

    [Fact]
    public void A_snapshot_of_rails_read_before_stations_were_has_no_stations_on_the_map()
    {
        WorldMapResponse map = MapOf(Document with { Rails = Document.Rails! with { Stations = null, BufferStops = null } });

        Assert.Equal((0, 0), (map.Rails.Stations.Count, map.Rails.BufferStops.Count));
    }

    [Fact]
    public void A_buffer_stop_is_on_the_map_at_the_track_end_it_closes_facing_out_of_the_track()
    {
        BufferStopResponse stop = Assert.Single(MapOf(WithSwitchAndBufferStop()).Rails.BufferStops);

        Assert.Equal(("stop", 150, 0, 1, 0), (stop.Id, stop.At.X, stop.At.Y, stop.Towards.X, stop.Towards.Y));
    }

    [Fact]
    public void A_buffer_stop_is_on_the_map_with_the_track_it_closes()
    {
        BufferStopResponse stop = Assert.Single(MapOf(WithSwitchAndBufferStop()).Rails.BufferStops);

        Assert.Equal("left", stop.Track);
    }

    private static WorldMapResponse MapOf(SnapshotDocument snapshot) => WorldMap.For(snapshot, PipeTestWorld.ResultOf(snapshot));

    private static List<MapConveyor> PipesFedBy(SnapshotDocument snapshot, string machine)
    {
        HashSet<string> fed = [.. snapshot.Connections.Where(connection => connection.From == machine).Select(connection => connection.To)];
        List<MapConveyor> pipes = [.. MapOf(snapshot).Conveyors.Where(conveyor => conveyor.Kind == MapConveyorKind.Pipe && fed.Contains(conveyor.Id))];
        Assert.NotEmpty(pipes);
        return pipes;
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_belt_has_no_head_lift()
    {
        Assert.All(Map.Conveyors.Where(conveyor => conveyor.Kind == MapConveyorKind.Belt), belt => Assert.Null(belt.HeadLift));
    }

    [Fact]
    public void Splitters_and_mergers_are_not_drawn_as_conveyors()
    {
        HashSet<string> withoutCurve = [.. Document.Buildables.Where(buildable => buildable.Curve is null).Select(buildable => buildable.Id)];

        Assert.DoesNotContain(Map.Conveyors, conveyor => withoutCurve.Contains(conveyor.Id));
        Assert.Equal(Document.Buildables.Count(buildable => buildable.Curve is not null), Map.Conveyors.Count);
    }

    [Fact]
    public void A_lift_is_drawn_as_a_belt_straight_up_from_where_it_stands()
    {
        MapConveyor lift = Map.Conveyors.Single(conveyor => conveyor.Id == Id("Build_ConveyorLiftMk1_C_2147312952"));

        Assert.Equal(MapConveyorKind.Belt, lift.Kind);
        Assert.Equal(400, lift.Curve[1].Location.Z - lift.Curve[0].Location.Z, 3);
    }

    [Fact]
    public void A_machine_faces_the_way_it_was_built()
    {
        Assert.Equal(90, Map.Machines.Single(machine => machine.Id == SmelterA).Yaw, 3);
    }

    [Fact]
    public void Splitters_and_mergers_are_on_the_map_where_belts_meet_them()
    {
        HashSet<string> logistics = [.. Map.Logistics.Select(buildable => buildable.Id)];

        Assert.Contains(Id("Build_ConveyorAttachmentSplitter_C_2147304077"), logistics);
        Assert.Contains(Map.Logistics, buildable => buildable.ClassName == "Build_ConveyorAttachmentMergerPriority_C");
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_sink_is_on_the_map_as_a_consumer()
    {
        Assert.Contains(Map.Consumers, consumer => consumer.ClassName == "Build_ResourceSink_C");
    }

    [Fact]
    public void The_map_has_the_footprints_of_the_buildings_on_it()
    {
        FootprintDocument constructor = Assert.Single(Map.Footprints, footprint => footprint.Id == "Build_ConstructorMk1_C");

        Assert.Equal((-400m, 400m), (constructor.MinX, constructor.MaxX));
    }

    [Fact]
    public void The_map_has_each_footprints_volumes_to_draw_a_building_in_3D()
    {
        FootprintDocument constructor = Assert.Single(Map.Footprints, footprint => footprint.Id == "Build_ConstructorMk1_C");

        Assert.Equal(1000m, Assert.Single(constructor.Volumes!).MaxZ);
    }

    [Fact]
    public void A_belt_on_the_map_shows_what_it_carries()
    {
        MapConveyor belt = Map.Conveyors.Single(conveyor => conveyor.Id == Id("Build_ConveyorBeltMk1_C_2147303056"));

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 7 }, belt.Contents);
    }

    [Fact]
    public void A_belt_on_the_map_says_how_many_of_its_ends_are_connected_to_nothing()
    {
        int LooseEnds(string id) => Map.Conveyors.Single(conveyor => conveyor.Id == Id(id)).LooseEnds;

        Assert.Equal((1, 0), (LooseEnds("Build_ConveyorBeltMk6_C_2147274025"), LooseEnds("Build_ConveyorBeltMk1_C_2147303056")));
    }

    [Fact]
    public void A_splitter_on_the_map_shows_what_is_in_its_buffer()
    {
        MapBuilding splitter = Map.Logistics.Single(buildable => buildable.Id == Id("Build_ConveyorAttachmentSplitter_C_2147304077"));

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 2 }, splitter.Contents);
    }

    [Fact]
    public void A_machine_on_the_map_shows_its_ingredients_and_the_products_waiting_to_leave()
    {
        MapMachine smelter = Map.Machines.Single(machine => machine.Id == SmelterA);

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 100 }, smelter.InputContents);
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronIngot_C"] = 98 }, smelter.OutputContents);
    }
}
