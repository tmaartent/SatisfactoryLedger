using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A30")]
public class StationFuelSnapshotTests
{
    private static readonly ItemId Coal = ItemId.Of("Desc_Coal_C");
    private static readonly BuildableId Station = BuildableId.Of("Persistent_Level:PersistentLevel.Build_TruckStation_C_1");
    private static readonly BuildableId Belt = BuildableId.Of("Persistent_Level:PersistentLevel.Build_ConveyorBeltMk1_C_1");
    private static readonly BuildableId Dock = BuildableId.Of("Persistent_Level:PersistentLevel.Build_VehiclePathNode_DockingStation_C_1");

    [Fact]
    public void A_snapshot_keeps_the_fuel_slot_and_the_fuel_belt_of_a_truck_station()
    {
        StationFuelDocument fuel = Assert.Single(World(new StationFuel([Coal], Belt)).VehiclePaths!.Stations).Fuel!;

        Assert.Equal(["Desc_Coal_C"], fuel.InSlot);
        Assert.Equal(Belt.Id, fuel.Belt);
    }

    [Fact]
    public void The_analysis_is_told_that_a_station_filled_by_hand_can_refuel()
    {
        Assert.True(CanRefuel(World(new StationFuel([Coal], Belt: null))));
    }

    [Fact]
    public void The_analysis_is_told_that_a_station_without_fuel_cant_refuel()
    {
        Assert.False(CanRefuel(World(new StationFuel([], Belt: null))));
    }

    [Fact]
    public void An_older_snapshot_doesnt_know_the_fuel_of_a_station_without_a_belt_or_pipe_so_its_vehicles_are_not_checked()
    {
        SnapshotDocument older = SnapshotDocument.FromJson((World(fuel: null) with { Version = 18 }).ToJson());

        Assert.Null(CanRefuel(older));
        var report = VehiclePathsResult.Compute(VehiclePathsDocument.From(older)).VehicleRisks;
        Assert.DoesNotContain(report.Risks, risk => risk.Kind == Contracts.VehiclePaths.VehicleRiskKind.NoFuelOnTheRoute);
        Assert.StartsWith(
            "1 vehicle was skipped",
            Assert.Single(report.Kinds, kind => kind.Kind == Contracts.VehiclePaths.VehicleRiskKind.NoFuelOnTheRoute).NotCheckedBecause,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, false, false)]
    [InlineData(false, true, null)]
    public void An_older_snapshot_knows_the_slot_of_a_station_among_its_buildables_but_not_which_belt_brings_fuel(bool fuelInSlot, bool onABelt, bool? canRefuel)
    {
        SavedConsumer buildable = new(Station, "Build_TruckStation_C") { Burns = fuelInSlot ? new HashSet<string> { Coal.Id } : new HashSet<string>() };

        Assert.Equal(canRefuel, CanRefuel(World(fuel: null, buildable, onABelt)));
    }

    [Fact]
    public void A_snapshot_copies_the_energy_of_the_vehicles_fuels_and_of_no_other_item()
    {
        KeyValuePair<ItemId, decimal> energy = Assert.Single(LayoutOf(World(new StationFuel([Coal], Belt))).FuelMegajoules);

        Assert.Equal((Coal, 300), (energy.Key, energy.Value));
    }

    [Fact]
    public void A_snapshot_from_before_energies_were_copied_can_still_be_read_and_leaves_the_fuel_need_unknown()
    {
        SnapshotDocument world = World(new StationFuel([Coal], Belt));
        SnapshotDocument older = SnapshotDocument.FromJson((world with { Version = 19, VehiclePaths = world.VehiclePaths! with { FuelMegajoules = null } }).ToJson());

        Assert.Empty(LayoutOf(older).FuelMegajoules);
    }

    private static VehiclePathLayout LayoutOf(SnapshotDocument snapshot) => DocumentToVehiclePathLayout.LayoutOf(VehiclePathsDocument.From(snapshot).Layout!);

    private static bool? CanRefuel(SnapshotDocument snapshot) => Assert.Single(VehiclePathsDocument.From(snapshot).Layout!.Stations).CanRefuel;

    private static SnapshotDocument World(StationFuel? fuel, SavedConsumer? buildable = null, bool onABelt = false)
    {
        List<SavedBuildable> buildables = buildable is null ? [] : [buildable];
        if (onABelt)
        {
            buildables.Add(new SavedLogistics(Belt, "Build_ConveyorBeltMk1_C", LogisticsKind.Belt));
        }

        var saved = new SavedWorld(
            new SaveInfo("Trucks", 517554, new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc)),
            buildables,
            onABelt ? [new Connection(Belt, Station)] : [],
            [])
        {
            VehiclePaths = new SavedVehiclePaths(
                [],
                [new TruckStation(Station, "Stop", Dock, Unloads: false, Fluid: false, new PointInMetres(0, 0, 0)) { Fuel = fuel }],
                [new Vehicle(BuildableId.Of("Persistent_Level:PersistentLevel.BP_Truck_C_1"), Domain.VehiclePaths.VehicleType.Truck, "Hauler", [Dock]) { Fuel = Coal }]),
        };
        return SnapshotDocument.FromJson(SnapshotDocument.Create(saved, TestWorldSnapshot.Catalog).ToJson());
    }
}
