using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Drones;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

using DronePortDocument = SatisfactoryLedger.World.Contracts.Drones.DronePortDocument;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A31")]
public class DronePortSuppliesTests
{
    private const string Battery = "Desc_Battery_C";
    private const string Plate = "Desc_IronPlate_C";
    private static readonly BuildableId Home = Named("Build_DroneStation_C_1");
    private static readonly BuildableId FuelBelt = Named("Build_ConveyorBeltMk1_C_1");
    private static readonly BuildableId CargoBelt = Named("Build_ConveyorBeltMk1_C_2");
    private static readonly BuildableId Sorter = Named("Build_ConveyorAttachmentSplitterSmart_C_1");
    private static readonly BuildableId Container = Named("Build_StorageContainerMk1_C_1");

    private static readonly SavedDronePort Port = TestDrones.Port(Home) with { FuelBelt = FuelBelt, CargoBelt = CargoBelt };

    private static BuildableId Named(string name) => BuildableId.Of(TestWorldSnapshot.Id(name));

    private static SavedLogistics Belt(BuildableId id, params string[] carrying) =>
        new(id, "Build_ConveyorBeltMk1_C", LogisticsKind.Belt) { Contents = carrying.ToDictionary(item => item, _ => 1m) };

    private static (bool? CanRefuel, bool? HasCargoToSend) SuppliesOf(SavedDronePort port, SavedBuildable[] buildables, params Connection[] connections)
    {
        var saved = new SavedWorld(new SaveInfo("Drones", 517554, new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Utc)), buildables, connections, [])
        {
            Drones = new SavedDrones([port], []),
        };
        DronePortDocument answer = Assert.Single(DronesDocument.From(SnapshotDocument.FromJson(SnapshotDocument.Create(saved, TestWorldSnapshot.Catalog).ToJson())).Layout!.Ports);
        return (answer.CanRefuel, answer.HasCargoToSend);
    }

    private static (bool? CanRefuel, bool? HasCargoToSend) SuppliesOfThePortWithBothBelts(string[] onTheFuelBelt, string[] onTheCargoBelt) =>
        SuppliesOf(
            Port,
            [new SavedConsumer(Home, TestDrones.PortClass), Belt(FuelBelt, onTheFuelBelt), Belt(CargoBelt, onTheCargoBelt)],
            new Connection(FuelBelt, Home),
            new Connection(CargoBelt, Home));

    [Fact]
    public void A_port_without_belts_has_what_is_in_its_slot_and_its_own_inventory()
    {
        SavedDronePort empty = TestDrones.Port(Home);

        Assert.Equal((false, false), SuppliesOf(empty, []));
        Assert.Equal((true, false), SuppliesOf(empty with { FuelInSlot = [Battery] }, []));
        Assert.Equal((false, true), SuppliesOf(empty with { ToSend = new Dictionary<string, decimal> { [Plate] = 1 } }, []));
    }

    [Fact]
    public void Each_belt_brings_what_its_own_input_takes()
    {
        Assert.Equal((false, false), SuppliesOfThePortWithBothBelts([], []));
        Assert.Equal((true, false), SuppliesOfThePortWithBothBelts([Battery], []));
        Assert.Equal((false, true), SuppliesOfThePortWithBothBelts([], [Plate]));
    }

    [Fact]
    public void The_same_fuel_on_both_inputs_is_fuel_on_the_one_and_cargo_on_the_other()
    {
        Assert.Equal((true, true), SuppliesOfThePortWithBothBelts([Battery], [Battery]));
        Assert.Equal((false, true), SuppliesOfThePortWithBothBelts([], [Battery]));
    }

    [Fact]
    public void A_port_whose_only_belt_brings_its_fuel_has_nothing_to_send()
    {
        Assert.Equal(
            (true, false),
            SuppliesOf(Port with { CargoBelt = null }, [new SavedConsumer(Home, TestDrones.PortClass), Belt(FuelBelt, Battery)], new Connection(FuelBelt, Home)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_container_behind_a_sorting_splitter_brings_its_stock_to_the_input_its_line_ends_at(bool onTheCargoInput)
    {
        BuildableId last = onTheCargoInput ? CargoBelt : FuelBelt;

        Assert.Equal(
            (!onTheCargoInput, onTheCargoInput),
            SuppliesOf(
                Port,
                [
                    new SavedConsumer(Home, TestDrones.PortClass),
                    Belt(FuelBelt),
                    Belt(CargoBelt),
                    new SavedLogistics(Sorter, "Build_ConveyorAttachmentSplitterSmart_C", LogisticsKind.Splitter) { SortRules = [new SortRule(0, SortRuleKind.Item, ItemId.Of(Battery))] },
                    new SavedLogistics(Container, "Build_StorageContainerMk1_C", LogisticsKind.StorageContainer) { Stock = new Dictionary<string, decimal> { [Battery] = 500 } },
                ],
                new Connection(FuelBelt, Home),
                new Connection(CargoBelt, Home),
                new Connection(Sorter, last),
                new Connection(Container, Sorter)));
    }

    [Fact]
    public void What_a_drone_brought_to_the_port_is_nothing_to_send()
    {
        SavedProvider unloading = new(Home, TestDrones.PortClass, Node: null, ClockSpeed.Percent(100)) { Stock = new Dictionary<string, decimal> { [Plate] = 400 } };

        Assert.Equal((false, false), SuppliesOf(TestDrones.Port(Home), [unloading]));
    }

    [Fact]
    public void A_snapshot_from_before_drones_were_read_has_no_ports_to_ask_about()
    {
        SnapshotDocument snapshot = SnapshotDocument.FromJson(File.ReadAllText("Fixtures/RailTestWorldSnapshotV17.json"));

        Assert.Null(DronesDocument.From(snapshot).Layout);
    }
}
