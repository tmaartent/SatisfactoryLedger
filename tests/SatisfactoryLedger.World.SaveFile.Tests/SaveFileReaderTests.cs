using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Domain;

using static SatisfactoryLedger.World.SaveFile.Tests.TestWorldSave;

namespace SatisfactoryLedger.World.SaveFile.Tests;

public class SaveFileReaderTests
{
    [Fact]
    public void A_save_tells_its_session_name_and_game_build()
    {
        Assert.Equal("Development", Save.Info.SessionName);
        Assert.Equal(517554, Save.Info.GameBuild);
    }

    [Fact]
    public void The_smelters_constructors_and_packager_are_machines_with_their_recipes()
    {
        Dictionary<BuildableId, string?> recipes = Save.Buildables.OfType<SavedMachine>()
            .ToDictionary(machine => machine.Id, machine => machine.Recipe);

        Assert.Equal(
            new Dictionary<BuildableId, string?>
            {
                [SmelterA] = "Recipe_IngotIron_C",
                [SmelterB] = "Recipe_IngotIron_C",
                [ConstructorC] = "Recipe_IronPlate_C",
                [ConstructorD] = "Recipe_IronRod_C",
                [Packager] = "Recipe_PackagedWater_C",
            },
            recipes);
    }

    [Fact]
    public void A_machine_without_a_saved_clock_speed_runs_at_100_percent()
    {
        Assert.Equal(ClockSpeed.Percent(100), Get<SavedMachine>(SmelterA).ClockSpeed);
    }

    [Fact]
    [Trait("Rule", "BR-B9")]
    public void A_saved_clock_speed_is_read_to_the_game_precision_of_four_decimals()
    {
        Assert.Equal(ClockSpeed.Percent(33.3333m), Get<SavedMachine>(SmelterB).ClockSpeed);
    }

    [Fact]
    public void An_underclocked_constructor_keeps_its_clock_speed()
    {
        Assert.Equal(ClockSpeed.Percent(75), Get<SavedMachine>(ConstructorC).ClockSpeed);
    }

    [Fact]
    public void A_machine_without_somersloops_has_no_production_boost()
    {
        Assert.Equal(1m, Get<SavedMachine>(ConstructorC).ProductionBoost);
    }

    [Fact]
    public void The_miner_is_a_provider_on_its_resource_node()
    {
        SavedProvider miner = Get<SavedProvider>(Miner);

        Assert.Equal("Build_MinerMk1_C", miner.ClassName);
        Assert.Equal("BP_ResourceNode35", miner.Node);
        Assert.Equal(ClockSpeed.Percent(100), miner.ClockSpeed);
    }

    [Fact]
    public void A_buildable_stands_where_the_save_puts_it_in_game_units()
    {
        SavedPosition position = Get<SavedProvider>(Miner).Position!;

        Assert.Equal(256611.66, position.X, tolerance: 0.01);
        Assert.Equal(-197978.56, position.Y, tolerance: 0.01);
        Assert.Equal(3700.01, position.Z, tolerance: 0.01);
    }

    [Fact]
    public void The_water_extractor_is_a_provider()
    {
        Assert.Equal("Build_WaterPump_C", Get<SavedProvider>(WaterExtractor).ClassName);
    }

    [Fact]
    public void A_water_extractor_pumps_water_whatever_it_stands_in()
    {
        Assert.Equal("Desc_Water_C", Get<SavedProvider>(WaterExtractor).Resource);
    }

    [Fact]
    public void What_a_miner_extracts_depends_on_its_node_so_the_adapter_leaves_it_open()
    {
        Assert.Null(Get<SavedProvider>(Miner).Resource);
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_freight_platform_with_a_belt_on_its_output_unloads_so_it_is_a_provider()
    {
        Assert.Equal("Build_TrainDockingStation_C", Get<SavedProvider>(FreightPlatformUnloading).ClassName);
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_freight_platform_with_a_belt_on_its_input_loads_so_it_is_a_consumer()
    {
        Assert.Equal("Build_TrainDockingStation_C", Get<SavedConsumer>(FreightPlatformLoading).ClassName);
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void A_loading_platform_holds_what_is_loaded_onto_it()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronRod_C"] = 822 }, Get<SavedConsumer>(FreightPlatformLoading).Stock);
    }

    [Fact]
    [Trait("Rule", "BR-A7")]
    public void A_world_without_a_dimensional_depot_holds_nothing_in_one()
    {
        Assert.Empty(Save.DepotStock);
    }

    [Fact]
    public void A_world_without_signs_has_none()
    {
        Assert.Empty(Save.Signs);
    }

    [Fact]
    [Trait("Rule", "BR-A9")]
    public void An_unloading_platform_holds_what_is_on_it()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronScrew_C"] = 7118 }, Get<SavedProvider>(FreightPlatformUnloading).Stock);
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_drone_port_with_belts_on_both_sides_is_a_provider_holding_what_drones_brought()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_ModularFrame_C"] = 121 }, Get<SavedProvider>(DronePort).Stock);
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_truck_station_that_unloads_is_a_provider_holding_its_cargo_but_not_its_fuel()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronPlate_C"] = 140 }, Get<SavedProvider>(TruckStationUnloading).Stock);
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_truck_station_that_only_loads_is_a_consumer()
    {
        Assert.Equal("Build_TruckStation_C", Get<SavedConsumer>(TruckStationLoading).ClassName);
    }

    [Fact]
    [Trait("Rule", "BR-A16")]
    public void A_drone_port_burns_the_fuel_in_its_fuel_slot()
    {
        Assert.Equal(["Desc_PackagedRocketFuel_C"], Get<SavedProvider>(DronePort).Burns!);
    }

    [Fact]
    public void A_truck_station_that_only_loads_burns_the_fuel_in_its_fuel_slot()
    {
        Assert.Equal(["Desc_Fuel_C"], Get<SavedConsumer>(TruckStationLoading).Burns!);
    }

    [Fact]
    public void A_truck_station_that_unloads_burns_the_fuel_in_its_fuel_slot()
    {
        Assert.Equal(["Desc_PackagedRocketFuel_C"], Get<SavedProvider>(TruckStationUnloading).Burns!);
    }

    [Fact]
    public void A_freight_platform_burns_nothing()
    {
        Assert.Null(Get<SavedProvider>(FreightPlatformUnloading).Burns);
    }

    [Fact]
    public void A_storage_container_holds_its_stock()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronScrew_C"] = 1013 }, Get<SavedLogistics>(ScrewContainer).Stock);
    }

    [Fact]
    public void An_empty_storage_container_holds_nothing()
    {
        Assert.Empty(Get<SavedLogistics>(Id("Build_StorageContainerMk2_C_2147239114")).Stock!);
    }

    [Fact]
    public void A_station_is_connected_to_its_belts()
    {
        Assert.Contains(new Connection(FreightPlatformUnloading, Id("Build_ConveyorBeltMk1_C_2147417128")), Save.Connections);
        Assert.Contains(new Connection(Id("Build_ConveyorBeltMk1_C_2147401246"), FreightPlatformLoading), Save.Connections);
    }

    [Fact]
    public void The_smart_splitter_keeps_its_rules_per_output()
    {
        Assert.Equal(
            [new SortRule(0, SortRuleKind.Any), new SortRule(2, SortRuleKind.None), new SortRule(1, SortRuleKind.Overflow)],
            Get<SavedLogistics>(SmartSplitter).SortRules!);
    }

    [Fact]
    public void A_plain_splitter_has_no_rules()
    {
        Assert.Null(Get<SavedLogistics>(Splitter).SortRules);
    }

    [Fact]
    public void A_belt_leaving_a_smart_splitter_knows_which_output_it_leaves_from()
    {
        Assert.Contains(new Connection(SmartSplitter, BeltIntoContainer, FromPort: 0), Save.Connections);
        Assert.Contains(new Connection(SmartSplitter, Id("Build_ConveyorBeltMk1_C_2147281116"), FromPort: 1), Save.Connections);
    }

    [Fact]
    public void A_belt_entering_a_merger_knows_which_input_it_enters_by()
    {
        Assert.All(Save.Connections.Where(connection => connection.To == PriorityMerger),
            connection => Assert.NotNull(connection.ToPort));
    }

    [Fact]
    public void A_priority_merger_keeps_its_priority_per_input()
    {
        Assert.Equal([2, 0, 0], Get<SavedLogistics>(PriorityMerger).InputPriorities!);
        Assert.Contains(new Connection(Id("Build_ConveyorBeltMk1_C_2147295053"), PriorityMerger, ToPort: 0), Save.Connections);
    }

    [Fact]
    public void A_plain_merger_has_no_priorities()
    {
        Assert.All(Save.Buildables.OfType<SavedLogistics>().Where(logistics => logistics.ClassName == "Build_ConveyorAttachmentMerger_C"),
            merger => Assert.Null(merger.InputPriorities));
    }

    [Fact]
    [Trait("Rule", "BR-W1")]
    public void A_fluid_truck_station_that_unloads_is_a_provider_holding_its_fluid_in_cubic_metres()
    {
        SavedProvider station = Get<SavedProvider>(FluidTruckStationUnloading);

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_Water_C"] = 680.37m }, station.Stock);
        Assert.Equal(["Desc_PackagedRocketFuel_C"], station.Burns!);
    }

    [Fact]
    [Trait("Rule", "BR-W8")]
    public void A_fluid_truck_station_that_loads_is_a_consumer_that_burns_its_fuel()
    {
        Assert.Equal(["Desc_PackagedRocketFuel_C"], Get<SavedConsumer>(FluidTruckStationLoading).Burns!);
    }

    [Fact]
    public void A_fluid_truck_station_is_fed_fuel_over_its_fuel_belt()
    {
        Assert.Contains(new Connection(Id("Build_ConveyorBeltMk1_C_2147393153"), FluidTruckStationUnloading), Save.Connections);
    }

    [Fact]
    public void A_fluid_buffer_holds_the_fluid_of_its_pipe_network_in_cubic_metres()
    {
        Dictionary<string, decimal> stock = new(Get<SavedLogistics>(FluidBuffer).Stock!);

        Assert.Equal(["Desc_Water_C"], stock.Keys);
        Assert.Equal(404, stock["Desc_Water_C"], 0);
    }

    [Fact]
    public void A_fluid_buffer_on_the_pipe_network_numbered_0_holds_its_fluid()
    {
        SavedLogistics buffer = Assert.IsType<SavedLogistics>(Assert.Single(PipeTestWorldSave.Buildables, buildable => buildable.Id == BufferOnNetworkZero));

        Assert.Equal(["Desc_Water_C"], buffer.Stock!.Keys);
        Assert.Equal(56, buffer.Stock["Desc_Water_C"], 0);
    }

    [Fact]
    public void A_pipe_holds_the_fluid_of_its_pipe_network_in_cubic_metres()
    {
        Dictionary<string, decimal> contents = new(Get<SavedLogistics>(Pipeline).Contents!);

        Assert.Equal(["Desc_Water_C"], contents.Keys);
        Assert.Equal(92.66m, contents["Desc_Water_C"], 2);
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_pump_pushes_into_what_its_second_connection_is_linked_to()
    {
        SavedLogistics pump = Save.Buildables.OfType<SavedLogistics>().Single(logistics => logistics.ClassName == "Build_PipelinePumpMk2_C");

        Assert.Equal(Id("Build_PipelineMK2_C_2147409670"), pump.PumpsInto);
    }

    [Fact]
    public void A_pipe_pushes_into_nothing()
    {
        Assert.Null(Get<SavedLogistics>(Pipeline).PumpsInto);
    }

    [Fact]
    [Trait("Rule", "BR-A22")]
    public void A_pump_without_a_power_line_has_no_power_connection()
    {
        SavedLogistics pump = Save.Buildables.OfType<SavedLogistics>().Single(logistics => logistics.ClassName == "Build_PipelinePumpMk2_C");

        Assert.False(pump.HasPowerConnection);
    }

    [Fact]
    public void A_pipe_has_no_power_connection_to_speak_of()
    {
        Assert.Null(Get<SavedLogistics>(Pipeline).HasPowerConnection);
    }

    [Fact]
    public void A_pipe_has_no_flow_limit()
    {
        Assert.Null(Get<SavedLogistics>(Pipeline).FlowLimit);
    }

    [Fact]
    public void The_sink_is_a_consumer()
    {
        Assert.Equal("Build_ResourceSink_C", Get<SavedConsumer>(Sink).ClassName);
    }

    [Theory]
    [InlineData("Build_ConveyorBeltMk1_C_2147317296", "Build_ConveyorBeltMk1_C", LogisticsKind.Belt)]
    [InlineData("Build_ConveyorLiftMk1_C_2147312952", "Build_ConveyorLiftMk1_C", LogisticsKind.Lift)]
    [InlineData("Build_ConveyorBeltMk6_C_2147290960", "Build_ConveyorBeltMk6_C", LogisticsKind.Belt)]
    [InlineData("Build_ConveyorAttachmentSplitter_C_2147304077", "Build_ConveyorAttachmentSplitter_C", LogisticsKind.Splitter)]
    [InlineData("Build_ConveyorAttachmentSplitterSmart_C_2147286684", "Build_ConveyorAttachmentSplitterSmart_C", LogisticsKind.Splitter)]
    [InlineData("Build_ConveyorAttachmentMergerPriority_C_2147471421", "Build_ConveyorAttachmentMergerPriority_C", LogisticsKind.Merger)]
    [InlineData("Build_StorageContainerMk2_C_2147277594", "Build_StorageContainerMk2_C", LogisticsKind.StorageContainer)]
    [InlineData("Build_Pipeline_C_2147257932", "Build_Pipeline_C", LogisticsKind.Pipe)]
    [InlineData("Build_PipelineMK2_NoIndicator_C_2147257019", "Build_PipelineMK2_NoIndicator_C", LogisticsKind.Pipe)]
    public void Belts_lifts_splitters_mergers_containers_and_pipes_are_logistics_with_their_class(
        string name, string className, LogisticsKind kind)
    {
        SavedLogistics logistics = Get<SavedLogistics>(Id(name));

        Assert.Equal(className, logistics.ClassName);
        Assert.Equal(kind, logistics.Kind);
    }

    [Fact]
    public void Poles_supports_flow_indicators_and_the_coupon_shop_are_not_part_of_the_world()
    {
        Assert.DoesNotContain(Save.Buildables, buildable =>
            buildable.ClassName is "Build_ConveyorPole_C" or "Build_PipelineSupport_C"
                or "Build_PipelineFlowIndicator_C" or "Build_ResourceSinkShop_C");
    }

    [Fact]
    public void The_test_world_has_nothing_the_adapter_does_not_support_yet()
    {
        Assert.Empty(Save.Unsupported);
    }

    [Fact]
    public void Items_flow_from_the_miner_over_the_lift_to_the_splitter()
    {
        BuildableId beltAfterLift = Id("Build_ConveyorBeltMk1_C_2147303056");

        Assert.Contains(new Connection(Miner, FirstBelt), Save.Connections);
        Assert.Contains(new Connection(FirstBelt, Lift), Save.Connections);
        Assert.Contains(new Connection(Lift, beltAfterLift), Save.Connections);
        Assert.Contains(new Connection(beltAfterLift, Splitter), Save.Connections);
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void Water_flows_from_the_extractor_through_the_pipe_network_into_the_packager()
    {
        BuildableId hub = PipeNetwork.HubOf(new[] { Pipeline, CleanPipeline }.MinBy(id => id.Id, StringComparer.Ordinal)!);

        Assert.Contains(new Connection(WaterExtractor, Pipeline), Save.Connections);
        Assert.Contains(new Connection(Pipeline, hub), Save.Connections);
        Assert.Contains(new Connection(hub, CleanPipeline), Save.Connections);
        Assert.Contains(new Connection(CleanPipeline, Packager), Save.Connections);
    }

    [Fact]
    [Trait("Rule", "BR-A6")]
    public void A_pipe_network_is_a_logistics_hub_that_stands_nowhere()
    {
        List<SavedLogistics> hubs = [.. Save.Buildables.OfType<SavedLogistics>().Where(logistics => logistics.Kind == LogisticsKind.PipeNetwork)];

        Assert.NotEmpty(hubs);
        Assert.All(hubs, hub => Assert.Equal(("PipeNetwork", (SavedPosition?)null), (hub.ClassName, hub.Position)));
    }

    [Fact]
    public void An_unconnected_input_or_belt_end_gives_no_connection()
    {
        Assert.DoesNotContain(Save.Connections, connection => connection.To == ConstructorD);
        Assert.Single(Save.Connections, connection => connection.From == ConstructorD);
    }

    [Fact]
    public void Every_connection_is_between_buildables_of_the_world()
    {
        HashSet<BuildableId> ids = [.. Save.Buildables.Select(buildable => buildable.Id)];

        Assert.All(Save.Connections, connection =>
        {
            Assert.Contains(connection.From, ids);
            Assert.Contains(connection.To, ids);
        });
    }

    [Fact]
    public void A_file_that_is_not_a_save_is_rejected_with_a_clear_error()
    {
        using var notASave = new MemoryStream("this is not a save file"u8.ToArray());

        Assert.Throws<SaveFileException>(() => SaveFileReader.Read(notASave));
    }

    private static SavedLogistics Logistics(string name) =>
        Assert.IsType<SavedLogistics>(Save.Buildables.Single(buildable => buildable.Id == Id(name)));

    [Fact]
    public void A_straight_belt_runs_from_where_it_stands_to_its_end_point()
    {
        IReadOnlyList<SavedCurvePoint> curve = Logistics("Build_ConveyorBeltMk1_C_2147299536").Curve!;

        Assert.Equal(2, curve.Count);
        Assert.Equal((254400, -198000, 4199.99), (curve[0].Location.X, curve[0].Location.Y, Math.Round(curve[0].Location.Z, 2)));
        Assert.Equal((253500, -198000), (Math.Round(curve[1].Location.X), Math.Round(curve[1].Location.Y)));
    }

    [Fact]
    public void A_belt_keeps_every_point_of_its_curve_with_its_tangents()
    {
        IReadOnlyList<SavedCurvePoint> curve = Logistics("Build_ConveyorBeltMk1_C_2147303056").Curve!;

        Assert.Equal(8, curve.Count);
        Assert.Equal((-99.76, -6.86), (Math.Round(curve[0].LeaveTangent.X, 2), Math.Round(curve[0].LeaveTangent.Y, 2)));
    }

    [Fact]
    public void A_pipe_keeps_its_curve_too()
    {
        IReadOnlyList<SavedCurvePoint> curve = Logistics("Build_PipelineMK2_NoIndicator_C_2147257019").Curve!;

        Assert.Equal(6, curve.Count);
        Assert.Equal(1717.48 + 198.12, Math.Round(curve[^1].Location.Z, 2), 2);
    }

    [Fact]
    public void A_splitter_or_merger_has_no_curve()
    {
        Assert.All(
            Save.Buildables.OfType<SavedLogistics>().Where(logistics => logistics.Kind is LogisticsKind.Splitter or LogisticsKind.Merger),
            logistics => Assert.Null(logistics.Curve));
    }

    [Fact]
    public void A_lift_runs_straight_up_from_where_it_stands_to_its_top()
    {
        SavedLogistics lift = Assert.IsType<SavedLogistics>(Save.Buildables.Single(buildable => buildable.Id == TestWorldSave.Lift));

        IReadOnlyList<SavedCurvePoint> curve = lift.Curve!;

        Assert.Equal(2, curve.Count);
        Assert.Equal(lift.Position, curve[0].Location);
        Assert.Equal((0, 0, LiftHeight), (Math.Round(curve[1].Location.X - curve[0].Location.X), Math.Round(curve[1].Location.Y - curve[0].Location.Y), Math.Round(curve[1].Location.Z - curve[0].Location.Z)));
    }

    private const double LiftHeight = 400;

    [Fact]
    public void A_turned_belt_turns_its_curve_with_it()
    {
        var quarterTurn = new SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4(0, 0, MathF.Sqrt(0.5f), MathF.Sqrt(0.5f));

        SavedPosition turned = SavedProperties.Rotate(quarterTurn, new SavedPosition(100, 0, 0));

        Assert.Equal((0, 100, 0), (Math.Round(turned.X, 3), Math.Round(turned.Y, 3), Math.Round(turned.Z, 3)));
    }

    [Fact]
    public void A_buildable_keeps_which_way_it_faces()
    {
        Assert.Equal(90, Math.Round(Save.Buildables.Single(buildable => buildable.Id == SmelterA).Yaw), 0);
        Assert.Equal(-100, Math.Round(Save.Buildables.Single(buildable => buildable.Id == Id("Build_Packager_C_2147260704")).Yaw), 0);
    }

    [Fact]
    public void A_quarter_turn_about_the_vertical_axis_is_a_yaw_of_90_degrees()
    {
        var quarterTurn = new SatisfactorySaveNet.Abstracts.Maths.Vector.Vector4(0, 0, MathF.Sqrt(0.5f), MathF.Sqrt(0.5f));

        Assert.Equal(90, SaveFileReader.YawOf(quarterTurn), 3);
    }

    [Fact]
    public void A_belt_with_an_end_connected_to_nothing_has_a_loose_end()
    {
        Assert.Equal(1, Logistics("Build_ConveyorBeltMk6_C_2147274025").LooseEnds);
    }

    [Fact]
    public void A_belt_and_a_lift_connected_at_both_ends_have_no_loose_end()
    {
        Assert.Equal((0, 0), (Logistics("Build_ConveyorBeltMk1_C_2147303056").LooseEnds, Logistics("Build_ConveyorLiftMk1_C_2147312952").LooseEnds));
    }

    [Fact]
    public void A_belt_carries_the_items_its_conveyor_chain_has_on_it()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 7 }, Logistics("Build_ConveyorBeltMk1_C_2147303056").Contents);
    }

    [Fact]
    public void A_lift_carries_its_part_of_the_chain()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 3 }, Logistics("Build_ConveyorLiftMk1_C_2147312952").Contents);
    }

    [Fact]
    public void Items_are_counted_on_a_belt_whose_stretch_of_the_chain_wraps_around()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 8 }, Logistics("Build_ConveyorBeltMk1_C_2147299536").Contents);
    }

    [Fact]
    public void An_empty_belt_carries_nothing()
    {
        Assert.Empty(Logistics("Build_ConveyorBeltMk1_C_2147281116").Contents!);
    }

    [Fact]
    public void A_splitter_holds_what_is_in_its_buffer()
    {
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 2 }, Logistics("Build_ConveyorAttachmentSplitter_C_2147304077").Contents);
    }

    [Fact]
    public void A_machine_holds_its_ingredients_and_the_products_waiting_to_leave()
    {
        var smelter = Assert.IsType<SavedMachine>(Save.Buildables.Single(buildable => buildable.Id == SmelterA));

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_OreIron_C"] = 100 }, smelter.InputContents);
        Assert.Equal(new Dictionary<string, decimal> { ["Desc_IronIngot_C"] = 98 }, smelter.OutputContents);
    }

    [Fact]
    [Trait("Rule", "BR-A9")]
    public void Contents_are_not_stock()
    {
        Assert.Null(Logistics("Build_ConveyorBeltMk1_C_2147303056").Stock);
    }

    private static SavedConsumer GeneratorIn(BuildableId id) =>
        Assert.IsType<SavedConsumer>(GeneratorsSave.Buildables.Single(buildable => buildable.Id == id));

    [Theory]
    [Trait("Rule", "BR-A8")]
    [InlineData("Build_GeneratorNuclear_C_2147427188", "Desc_NuclearFuelRod_C")]
    [InlineData("Build_GeneratorCoal_C_2147408929", "Desc_CompactedCoal_C")]
    [InlineData("Build_GeneratorFuel_C_2147379250", "Desc_LiquidTurboFuel_C")]
    public void A_generator_burns_the_fuel_it_has_in_it(string name, string fuel)
    {
        Assert.Equal(fuel, GeneratorIn(Id(name)).Fuel);
    }

    [Fact]
    [Trait("Rule", "BR-A8")]
    public void A_generator_without_a_saved_clock_speed_runs_at_100_percent()
    {
        Assert.Equal(ClockSpeed.Percent(100), GeneratorIn(NuclearPlant).ClockSpeed);
    }

    [Fact]
    [Trait("Rule", "BR-A8")]
    public void A_sink_burns_nothing()
    {
        Assert.All(
            Save.Buildables.OfType<SavedConsumer>().Where(consumer => consumer.ClassName == "Build_ResourceSink_C"),
            sink => Assert.Null(sink.Fuel));
    }

    [Fact]
    [Trait("Rule", "BR-A8")]
    [Trait("Rule", "BR-A17")]
    public void A_generator_holds_the_fuel_in_it_and_its_water_in_litres()
    {
        var plant = Assert.IsType<SavedConsumer>(GeneratorsSave.Buildables.Single(buildable => buildable.Id == NuclearPlant));

        Assert.Equal(new Dictionary<string, decimal> { ["Desc_NuclearFuelRod_C"] = 50, ["Desc_Water_C"] = 50_000 }, plant.FuelContents);
    }

    [Fact]
    [Trait("Rule", "BR-A8")]
    public void A_nuclear_plants_waste_leaves_on_the_belt_on_its_output()
    {
        Assert.Contains(GeneratorsSave.Connections, connection => connection.From == NuclearPlant && connection.To == Id("Build_ConveyorBeltMk6_C_2147424725"));
    }

    [Fact]
    [Trait("Rule", "BR-A8")]
    public void A_generator_is_fed_water_by_a_pipe()
    {
        Assert.Contains(GeneratorsSave.Connections, connection => connection.From == Id("Build_PipelineMK2_C_2147412050") && connection.To == NuclearPlant);
    }
}
