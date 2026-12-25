using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Map;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Tests;

public class SnapshotDocumentTests
{
    private static readonly SavedWorld TestWorld = ReadTestWorld();

    private static SavedWorld ReadTestWorld()
    {
        using FileStream file = File.OpenRead("Fixtures/Development.sav");
        return SaveFileReader.Read(file);
    }

    private static BuildableId Id(string name) => BuildableId.Of($"Persistent_Level:PersistentLevel.{name}");

    private static readonly CatalogRecipe IngotIron =
        new("Recipe_IngotIron_C", "Build_SmelterMk1_C", 2, [new("Desc_OreIron_C", 1)], [new("Desc_IronIngot_C", 1)]);

    private static readonly CatalogRecipe IronPlate =
        new("Recipe_IronPlate_C", "Build_ConstructorMk1_C", 6, [new("Desc_IronIngot_C", 3)], [new("Desc_IronPlate_C", 2)]);

    private static readonly CatalogRecipe IronRod =
        new("Recipe_IronRod_C", "Build_ConstructorMk1_C", 4, [new("Desc_IronIngot_C", 1)], [new("Desc_IronRod_C", 1)]);

    private static readonly CatalogRecipe PackagedWater =
        new("Recipe_PackagedWater_C", "Build_Packager_C", 2, [new("Desc_Water_C", 2), new("Desc_FluidCanister_C", 2)], [new("Desc_PackagedWater_C", 2)]);

    private static readonly CatalogRecipe Screw =
        new("Recipe_Screw_C", "Build_ConstructorMk1_C", 6, [new("Desc_IronRod_C", 1)], [new("Desc_IronScrew_C", 4)]);

    private static SnapshotDocument Stored(params CatalogRecipe[] recipes) =>
        TestWorldSnapshot.Stored(TestWorldSnapshot.Catalog with { Recipes = recipes });

    private static T Find<T>(WorldGraph world, string name) where T : Buildable => Assert.IsType<T>(world.Find(Id(name)));

    [Fact]
    public void A_stored_snapshot_keeps_every_buildable_and_connection_of_the_save()
    {
        SnapshotDocument snapshot = Stored(IngotIron, IronPlate, IronRod, PackagedWater);

        Assert.Equal(new SnapshotCounts(Machines: 5, Providers: 7, Consumers: 8, Logistics: 58, Connections: 64), snapshot.Counts());
    }

    [Fact]
    public void The_iron_plate_factory_can_be_traced_in_a_stored_snapshot()
    {
        WorldGraph world = Stored(IngotIron, IronPlate, IronRod, PackagedWater).ToWorldGraph();

        FactoryMembers factory = new FactoryDefinition(
            [Id("Build_SmelterMk1_C_2147301226"), Id("Build_SmelterMk1_C_2147301500"), Id("Build_ConstructorMk1_C_2147291547")])
            .TraceMembers(world, new HashSet<ItemId>());

        Assert.Contains(Id("Build_ConveyorBeltMk1_C_2147276358"), factory.Logistics);
    }

    [Fact]
    public void A_snapshot_copies_only_the_recipes_its_machines_use()
    {
        SnapshotDocument snapshot = Stored(IngotIron, IronPlate, IronRod, PackagedWater, Screw);

        Assert.Equal(
            ["Recipe_IngotIron_C", "Recipe_IronPlate_C", "Recipe_IronRod_C", "Recipe_PackagedWater_C"],
            snapshot.Recipes.Select(recipe => recipe.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("Rule", "BR-W10")]
    public void A_recipe_the_catalog_does_not_know_is_listed_as_unknown()
    {
        SnapshotDocument snapshot = Stored(IngotIron, IronPlate, IronRod);

        Assert.Equal(["Recipe_PackagedWater_C"], snapshot.UnknownRecipes);
    }

    [Fact]
    [Trait("Rule", "BR-W10")]
    public void A_machine_with_an_unknown_recipe_stays_in_the_world_without_known_inputs_or_outputs()
    {
        WorldGraph world = Stored(IngotIron, IronPlate, IronRod).ToWorldGraph();

        Machine packager = Assert.IsType<Machine>(world.Find(Id("Build_Packager_C_2147260704")));
        Assert.Empty(packager.Consumes);
        Assert.Empty(packager.Produces);
    }

    [Fact]
    public void A_machine_with_a_known_recipe_consumes_and_produces_its_items()
    {
        WorldGraph world = Stored(IngotIron, IronPlate, IronRod, PackagedWater).ToWorldGraph();

        Machine constructorC = Assert.IsType<Machine>(world.Find(Id("Build_ConstructorMk1_C_2147291547")));
        Assert.Equal([ItemId.Of("Desc_IronIngot_C")], constructorC.Consumes);
        Assert.Equal([ItemId.Of("Desc_IronPlate_C")], constructorC.Produces);
    }

    [Fact]
    public void Clock_speeds_and_nodes_are_kept_exactly()
    {
        SnapshotDocument snapshot = Stored(IngotIron, IronPlate, IronRod, PackagedWater);

        Assert.Equal(33.3333m, snapshot.Buildables.Single(b => b.Id == Id("Build_SmelterMk1_C_2147301500").Id).ClockPercent);
        Assert.Equal("BP_ResourceNode35", snapshot.Buildables.Single(b => b.Id == Id("Build_MinerMk1_C_2147339296").Id).Node);
    }

    [Fact]
    public void Positions_are_kept_so_a_player_can_find_a_buildable_in_the_game()
    {
        PositionDocument position = Stored().Buildables.Single(b => b.Id == Id("Build_MinerMk1_C_2147339296").Id).Position!;

        Assert.Equal(256611.66, position.X, tolerance: 0.01);
    }

    [Fact]
    public void A_belt_keeps_its_curve_so_the_map_can_draw_it_as_built()
    {
        BuildableDocument belt = Stored().Buildables.Single(b => b.Id == Id("Build_ConveyorBeltMk1_C_2147303056").Id);

        Assert.Equal(8, belt.Curve!.Count);
        Assert.Equal(belt.Position!.X, belt.Curve[0].Location.X, tolerance: 0.01);
        Assert.Equal(belt.Position.Y, belt.Curve[0].Location.Y, tolerance: 0.01);
    }

    [Fact]
    public void A_belt_in_the_world_knows_what_it_carries()
    {
        var belt = Assert.IsType<Logistics>(Stored().ToWorldGraph().Find(BuildableId.Of(Id("Build_ConveyorBeltMk1_C_2147303056").Id)));

        Assert.Equal(7m, belt.Carrying[ItemId.Of("Desc_OreIron_C")]);
    }

    [Fact]
    public void A_belt_keeps_how_many_of_its_ends_are_connected_to_nothing()
    {
        BuildableDocument loose = Stored().Buildables.Single(b => b.Id == Id("Build_ConveyorBeltMk6_C_2147274025").Id);
        BuildableDocument connected = Stored().Buildables.Single(b => b.Id == Id("Build_ConveyorBeltMk1_C_2147303056").Id);

        Assert.Equal((1, 0), (loose.LooseEnds, connected.LooseEnds));
    }

    [Fact]
    public void A_snapshot_holds_where_each_vehicle_stood_and_which_way_it_faced()
    {
        VehiclePathLayoutDocument layout = TruckTestWorld.Document.VehiclePaths!;
        SavedPlaceDocument saved = Assert.Single(layout.Vehicles, vehicle => vehicle.Name == "v1").SavedPlace!;

        Assert.True(layout.HoldsSavedPlaces);
        Assert.Equal((227162, -159252, 90), (Math.Round(saved.Place.X), Math.Round(saved.Place.Y), Math.Round(saved.Yaw)));
    }

    [Fact]
    public void A_snapshot_from_before_saved_places_were_read_can_still_be_read_and_holds_none()
    {
        VehiclePathLayoutDocument layout = TruckTestWorld.Document.VehiclePaths!;
        string version20 = (TruckTestWorld.Document with
        {
            Version = 20,
            VehiclePaths = layout with { HoldsSavedPlaces = null, Vehicles = [.. layout.Vehicles.Select(vehicle => vehicle with { SavedPlace = null })] },
        }).ToJson();

        SnapshotDocument read = SnapshotDocument.FromJson(version20);

        Assert.Equal(22, read.Version);
        Assert.Null(read.VehiclePaths!.HoldsSavedPlaces);
        Assert.All(read.VehiclePaths.Vehicles, vehicle => Assert.Null(vehicle.SavedPlace));
    }

    [Fact]
    public void A_snapshot_from_before_pipes_held_fluid_can_still_be_read_and_estimates_no_head_lift()
    {
        SnapshotDocument version14 = TestWorldSnapshot.Document with
        {
            Version = 14,
            Buildables = [.. TestWorldSnapshot.Document.Buildables.Select(buildable => buildable with { PumpsInto = null })],
            Pumps = null,
        };

        SnapshotDocument read = SnapshotDocument.FromJson(version14.ToJson());

        Assert.Equal(22, read.Version);
        Assert.All(WorldMap.For(read, PipeTestWorld.ResultOf(read)).Conveyors, conveyor => Assert.Null(conveyor.HeadLift));
    }

    [Fact]
    public void A_pump_keeps_whether_a_power_line_is_wired_to_it()
    {
        BuildableDocument pump = Stored().Buildables.Single(b => b.ClassName == "Build_PipelinePumpMk2_C");

        Assert.False(pump.HasPowerConnection);
    }

    [Fact]
    public void A_snapshot_from_before_pump_power_was_read_can_still_be_read_and_knows_none()
    {
        SnapshotDocument version15 = TestWorldSnapshot.Document with
        {
            Version = 15,
            Buildables = [.. TestWorldSnapshot.Document.Buildables.Select(buildable => buildable with { HasPowerConnection = null, FlowLimit = null })],
        };

        SnapshotDocument read = SnapshotDocument.FromJson(version15.ToJson());

        Assert.Equal(22, read.Version);
        Assert.All(read.Buildables, buildable => Assert.Null(buildable.HasPowerConnection));
    }

    [Fact]
    public void A_snapshot_from_before_loose_ends_were_read_can_still_be_read_and_knows_none()
    {
        SnapshotDocument version13 = TestWorldSnapshot.Document with
        {
            Version = 13,
            Buildables = [.. TestWorldSnapshot.Document.Buildables.Select(buildable => buildable with { LooseEnds = null })],
        };

        SnapshotDocument read = SnapshotDocument.FromJson(version13.ToJson());

        Assert.Equal(22, read.Version);
        Assert.All(read.Buildables, buildable => Assert.Null(buildable.LooseEnds));
    }

    [Fact]
    public void A_belt_keeps_what_it_carries()
    {
        BuildableDocument belt = Stored().Buildables.Single(b => b.Id == Id("Build_ConveyorBeltMk1_C_2147303056").Id);

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 7 }, belt.Contents);
    }

    [Fact]
    public void A_machine_keeps_its_ingredients_and_products_with_fluids_in_cubic_metres()
    {
        BuildableDocument packager = Stored().Buildables.Single(b => b.Id == Id("Build_Packager_C_2147260704").Id);
        BuildableDocument smelter = Stored().Buildables.Single(b => b.Id == Id("Build_SmelterMk1_C_2147301226").Id);

        Assert.Equal(50m, packager.InputContents!["Desc_Water_C"]);
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronIngot_C"] = 98 }, smelter.OutputContents);
    }

    [Fact]
    public void A_machine_in_the_world_knows_what_waits_to_leave_it()
    {
        var smelter = Assert.IsType<Machine>(Stored(TestWorldSnapshot.IngotIron).ToWorldGraph().Find(BuildableId.Of(Id("Build_SmelterMk1_C_2147301226").Id)));

        Assert.Equal((98m, 1m), (smelter.OutputStock![ItemId.Of("Desc_IronIngot_C")], smelter.Batches[ItemId.Of("Desc_IronIngot_C")]));
    }

    [Fact]
    public void A_machine_in_the_world_knows_how_many_of_its_products_fit_in_a_slot()
    {
        var constructor = Assert.IsType<Machine>(Stored(TestWorldSnapshot.IronPlate).ToWorldGraph().Find(BuildableId.Of(Id("Build_ConstructorMk1_C_2147291547").Id)));

        Assert.Equal(200, constructor.StackSizes[ItemId.Of("Desc_IronPlate_C")]);
    }

    [Fact]
    public void A_snapshot_from_before_contents_were_read_can_still_be_read_without_them()
    {
        SnapshotDocument withoutContents = TestWorldSnapshot.Document with
        {
            Version = 5,
            Buildables = [.. TestWorldSnapshot.Document.Buildables.Select(buildable => buildable with { Contents = null, InputContents = null, OutputContents = null })],
        };

        SnapshotDocument read = SnapshotDocument.FromJson(withoutContents.ToJson());

        Assert.Equal(22, read.Version);
        Assert.All(read.Buildables, buildable => Assert.Null(buildable.Contents));
    }

    [Fact]
    public void A_buildable_keeps_which_way_it_faces()
    {
        BuildableDocument smelter = Stored().Buildables.Single(b => b.Id == Id("Build_SmelterMk1_C_2147301226").Id);

        Assert.Equal(90, smelter.Yaw!.Value, 3);
    }

    [Fact]
    public void A_snapshot_copies_the_footprints_of_the_buildings_and_train_stations_it_has()
    {
        Assert.Equal(["Build_ConstructorMk1_C", "Build_SmelterMk1_C", "Build_TrainStation_C"], Stored().Footprints!.Select(footprint => footprint.Id));
    }

    [Fact]
    public void A_snapshot_copies_the_volumes_of_each_footprint_to_draw_its_buildings_in_3D()
    {
        FootprintDocument constructor = Stored().Footprints!.Single(footprint => footprint.Id == "Build_ConstructorMk1_C");

        Assert.Equal([new VolumeDocument(-400, -500, 0, 400, 500, 1000, 0, 0, 0, 1, 0, 0, 0)], constructor.Volumes!);
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void A_snapshot_keeps_the_size_of_every_storage_its_world_has()
    {
        Assert.Equal(
            [("Build_PipeStorageTank_C", 0, 400m), ("Build_StorageContainerMk2_C", 48, 0m), ("Build_TrainDockingStation_C", 48, 0m)],
            Stored().Storages!.Select(storage => (storage.Id, storage.Slots, storage.FluidCubicMetres)));
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void A_station_that_loads_takes_until_its_inventory_is_full()
    {
        Consumer station = Find<Consumer>(Stored().ToWorldGraph(), "Build_TrainDockingStation_C_2147409101");

        Assert.Equal((InventoryKind.Slots, 48m, 822m), (station.Inventory!.Kind, station.Inventory.Size, station.Inventory.Holds[ItemId.Of("Desc_IronRod_C")]));
        Assert.True(station.Inventory.Takes(ItemId.Of("Desc_IronRod_C")));
    }

    [Fact]
    public void A_snapshot_from_before_pipe_links_can_still_be_read_and_follows_no_pipes()
    {
        string version12 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":12", StringComparison.Ordinal);

        SnapshotDocument read = SnapshotDocument.FromJson(version12);

        Assert.Equal(22, read.Version);
        Assert.Empty((read with { PipeLinks = null }).PipeNeighbours());
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void A_snapshot_from_before_inventories_can_still_be_read_and_takes_everything()
    {
        string version11 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":11", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version11).Version);
    }

    [Fact]
    public void A_snapshot_from_before_lifts_had_a_curve_can_still_be_read()
    {
        string version10 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":10", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version10).Version);
    }

    [Fact]
    public void A_snapshot_from_before_volumes_can_still_be_read()
    {
        string version9 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":9", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version9).Version);
    }

    [Fact]
    public void A_snapshot_from_before_curves_were_read_can_still_be_read_without_them()
    {
        SnapshotDocument withoutCurves = TestWorldSnapshot.Document with
        {
            Version = 4,
            Buildables = [.. TestWorldSnapshot.Document.Buildables.Select(buildable => buildable with { Curve = null })],
        };

        SnapshotDocument read = SnapshotDocument.FromJson(withoutCurves.ToJson());

        Assert.Equal(22, read.Version);
        Assert.All(read.Buildables, buildable => Assert.Null(buildable.Curve));
    }

    [Fact]
    public void A_snapshot_document_says_which_version_of_the_format_it_is()
    {
        Assert.Equal(22, Stored().Version);
    }

    [Fact]
    public void A_snapshot_holds_the_tracks_of_its_save_and_how_they_are_joined()
    {
        Wire.RailLayoutDocument rails = Stored().Rails!;

        Assert.Equal((4, 3), (rails.Tracks.Count, rails.Joins.Count));
        Assert.All(rails.Tracks, track => Assert.True(track.Curve.Count >= 2));
    }

    [Fact]
    public void A_stored_version_17_snapshot_reads_its_rails_the_same_and_writes_them_back_as_the_same_json()
    {
        string stored = File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json");
        string? before = System.Text.Json.Nodes.JsonNode.Parse(stored)!["rails"]?.ToJsonString();

        SnapshotDocument read = SnapshotDocument.FromJson(stored);
        string? after = System.Text.Json.Nodes.JsonNode.Parse(read.ToJson())!["rails"]?.ToJsonString();

        Assert.Equal(22, read.Version);
        Assert.NotNull(before);
        Assert.Equal(before, after);
    }

    [Fact]
    public void A_snapshot_from_before_rails_were_read_does_not_hold_the_rails()
    {
        SnapshotDocument version16 = TestWorldSnapshot.Document with { Version = 16, Rails = null };

        SnapshotDocument read = SnapshotDocument.FromJson(version16.ToJson());

        Assert.Equal(22, read.Version);
        Assert.Null(read.Rails);
    }

    [Fact]
    public void A_snapshot_copies_only_the_extractors_belts_and_nodes_it_uses()
    {
        SnapshotDocument snapshot = TestWorldSnapshot.Document;

        Assert.Equal(["Build_MinerMk1_C", "Build_WaterPump_C"], snapshot.Extractors.Select(extractor => extractor.Id).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(snapshot.TransportTiers, tier => tier.Id == "Build_ConveyorBeltMk2_C");
        Assert.Equal(["BP_ResourceNode35"], snapshot.ResourceNodes.Select(node => node.Name));
    }

    [Fact]
    public void A_miner_is_no_station_so_it_never_takes_on_a_neighbours_cargo()
    {
        Assert.False(Find<Provider>(TestWorldSnapshot.Document.ToWorldGraph(), "Build_MinerMk1_C_2147339296").IsStation);
    }

    [Fact]
    [Trait("Rule", "BR-W9")]
    public void A_miner_offers_the_ore_of_its_node_at_its_extraction_rate()
    {
        Provider miner = Find<Provider>(TestWorldSnapshot.Document.ToWorldGraph(), "Build_MinerMk1_C_2147339296");

        Assert.Equal(new ItemOffer(ItemId.Of("Desc_OreIron_C"), Rate.PerMinute(60)), miner.Offer);
    }

    [Fact]
    [Trait("Rule", "BR-W9")]
    public void A_water_extractor_offers_water_at_its_extraction_rate()
    {
        Provider extractor = Find<Provider>(TestWorldSnapshot.Document.ToWorldGraph(), "Build_WaterPump_C_2147271168");

        Assert.Equal(new ItemOffer(ItemId.Of("Desc_Water_C"), Rate.PerMinute(120)), extractor.Offer);
    }

    [Fact]
    public void A_miner_on_a_node_the_catalog_does_not_know_has_no_known_offer()
    {
        SnapshotDocument snapshot = TestWorldSnapshot.Stored(TestWorldSnapshot.Catalog with { ResourceNodes = [] });

        Assert.Null(Find<Provider>(snapshot.ToWorldGraph(), "Build_MinerMk1_C_2147339296").Offer);
    }

    [Fact]
    public void A_belt_carries_the_capacity_of_its_tier()
    {
        Logistics belt = Find<Logistics>(TestWorldSnapshot.Document.ToWorldGraph(), "Build_ConveyorBeltMk1_C_2147276358");

        Assert.Equal(Rate.PerMinute(60), belt.Capacity);
    }

    [Fact]
    public void A_machine_asks_its_recipe_rate_per_minute_times_its_clock_speed()
    {
        Machine smelterB = Find<Machine>(TestWorldSnapshot.Document.ToWorldGraph(), "Build_SmelterMk1_C_2147301500");

        Assert.Equal(Rate.PerMinute(30) * ClockSpeed.Percent(33.3333m), smelterB.Demand[ItemId.Of("Desc_OreIron_C")]);
    }

    [Fact]
    public void A_snapshot_knows_which_of_the_items_it_uses_are_fluids()
    {
        Assert.Equal(["Desc_Water_C"], TestWorldSnapshot.Document.Fluids);
    }

    private const string CanisterContainer = "Build_StorageContainerMk2_C_2147239114";

    private static SnapshotDocument WithCanisters(decimal count) => SnapshotDocument.FromJson(SnapshotDocument.Create(
        TestWorldSnapshot.Saved with
        {
            Buildables =
            [
                .. TestWorldSnapshot.Saved.Buildables.Select(buildable => buildable.Id == BuildableId.Of(Id(CanisterContainer).Id)
                    ? buildable with { Stock = new Dictionary<string, decimal> { ["Desc_FluidCanister_C"] = count } }
                    : buildable),
            ],
        },
        TestWorldSnapshot.Catalog).ToJson());

    [Fact]
    public void A_container_keeps_its_stock_in_the_snapshot()
    {
        Logistics container = Find<Logistics>(WithCanisters(751).ToWorldGraph(), CanisterContainer);

        Assert.Equal(751, container.Stock[ItemId.Of("Desc_FluidCanister_C")]);
    }

    [Fact]
    public void A_buildable_without_stock_has_none()
    {
        Assert.Empty(Find<Logistics>(TestWorldSnapshot.Document.ToWorldGraph(), CanisterContainer).Stock);
    }

    [Fact]
    public void A_snapshot_from_before_stock_was_read_can_still_be_read()
    {
        string version2 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":2", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version2).Version);
    }

    [Fact]
    public void A_snapshot_from_before_drones_were_read_can_still_be_read()
    {
        string version7 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":7", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version7).Version);
    }

    [Fact]
    public void A_snapshot_from_before_pipe_networks_can_still_be_read()
    {
        string version8 = TestWorldSnapshot.Document.ToJson().Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":8", StringComparison.Ordinal);

        Assert.Equal(22, SnapshotDocument.FromJson(version8).Version);
    }

    [Fact]
    public void A_snapshot_imported_before_rates_were_copied_can_still_be_read_and_traced()
    {
        string version1 = TestWorldSnapshot.Document.ToJson()
            .Replace($"\"version\":{SnapshotDocument.CurrentVersion}", "\"version\":1", StringComparison.Ordinal);

        WorldGraph world = SnapshotDocument.FromJson(version1).ToWorldGraph();

        Assert.Null(Find<Provider>(world, "Build_MinerMk1_C_2147339296").Offer);
    }

    private static BuildableDocument Piece(string id, LogisticsKind kind = LogisticsKind.Pipe) =>
        new(id, BuildableDocumentRole.Logistics, kind switch
        {
            LogisticsKind.Pipe => "Build_Pipeline_C",
            LogisticsKind.PipeJunction => "Build_PipelineJunction_Cross_C",
            LogisticsKind.FluidBuffer => "Build_PipeStorageTank_C",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "not a pipe piece"),
        }, Kind: kind);

    private static SnapshotDocument OfPipes(IReadOnlyList<BuildableDocument> buildables, params (string A, string B)[] links) =>
        new(SnapshotDocument.CurrentVersion, buildables, [], [], [], [], [], [], [], [],
            PipeLinks: [.. links.Select(link => new PipeLinkDocument(link.A, link.B))]);

    private static List<string> Networks(SnapshotDocument snapshot) =>
        [.. snapshot.PipeNetworks().Select(network => string.Join(" ", network.Order(StringComparer.Ordinal))).Order(StringComparer.Ordinal)];

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void Pipes_that_dont_touch_make_separate_networks()
    {
        SnapshotDocument snapshot = OfPipes([Piece("a1"), Piece("a2"), Piece("b1"), Piece("b2")], ("a1", "a2"), ("b2", "b1"));

        Assert.Equal(["a1 a2", "b1 b2"], Networks(snapshot));
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void A_junction_joins_the_pipes_on_each_of_its_sides_into_one_network()
    {
        SnapshotDocument snapshot = OfPipes(
            [Piece("in"), Piece("j", LogisticsKind.PipeJunction), Piece("out1"), Piece("out2"), Piece("past")],
            ("in", "j"), ("j", "out1"), ("out2", "j"), ("out2", "past"));

        Assert.Equal(["in j out1 out2 past"], Networks(snapshot));
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void A_pipe_touching_nothing_is_a_network_of_its_own()
    {
        SnapshotDocument snapshot = OfPipes([Piece("a1"), Piece("a2"), Piece("alone"), Piece("buffer", LogisticsKind.FluidBuffer)], ("a1", "a2"));

        Assert.Equal(["a1 a2", "alone", "buffer"], Networks(snapshot));
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void A_belt_is_in_no_pipe_network()
    {
        SnapshotDocument snapshot = OfPipes(
            [Piece("pipe"), new BuildableDocument("belt", BuildableDocumentRole.Logistics, "Build_ConveyorBeltMk1_C", Kind: LogisticsKind.Belt)]);

        Assert.Equal(["pipe"], Networks(snapshot));
    }
}
