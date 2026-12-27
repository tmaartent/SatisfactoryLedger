using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Risks;
using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Domain.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Vehicles;

using Kind = SatisfactoryLedger.World.Contracts.VehiclePaths.VehicleRiskKind;
using Order = SatisfactoryLedger.World.Contracts.VehiclePaths.VehicleRiskOrder;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A30")]
public class FuelStopRiskTests
{
    private const string Coal = "Desc_Coal_C";
    private static readonly string Mine = TestWorldSnapshot.Id("Build_TruckStation_C_1");
    private static readonly string Smelter = TestWorldSnapshot.Id("Build_TruckStation_C_2");
    private static readonly string Foundry = TestWorldSnapshot.Id("Build_TruckStation_C_3");
    private static readonly string Fast = TestWorldSnapshot.Id("BP_Truck_C_1");
    private static readonly string Slow = TestWorldSnapshot.Id("BP_Truck_C_2");
    private static readonly string Lost = TestWorldSnapshot.Id("BP_Truck_C_3");

    private static readonly VehiclePathsResult Stored = VehiclePathsResult.FromJson(VehiclePathsResult.Compute(VehiclePathsDocument.From(World())).ToJson());

    private static TestAnalysis Bringing(double toTheMine, CouldBringUnreliable? unreliable = null) =>
        new TestAnalysis().CouldBring(Mine, Coal, toTheMine, unreliable).CouldBring(Smelter, Coal, 60);

    private static RiskKindDocument<Kind, Order> FuelStops(VehiclePathsResult result) =>
        Assert.Single(result.VehicleRisks.Kinds, kind => kind.Kind == Kind.FuelStopCantKeepUp);

    [Fact]
    public void A_fuel_stop_whose_vehicles_need_more_than_its_belts_could_bring_cant_keep_up()
    {
        VehiclesResponse answer = VehiclesResponse.From(Stored.WithTheFlow(Bringing(toTheMine: 14).Build(), error: null));

        VehicleRiskResponse risk = answer.VehicleRisks[Assert.Single(answer.Vehicles.Single(vehicle => vehicle.Id == Fast).RiskIndexes)];
        Assert.Equal((Kind.FuelStopCantKeepUp, Mine, Mine), (risk.Kind, risk.SitsAt, risk.Stop?.Station));
        Assert.Equal([Fast, Slow], risk.Vehicles);
        Assert.Equal([("needed", 15, "items/min"), ("the belts could bring", 14, "items/min")], risk.Numbers.Select(number => (number.Name, number.Value, number.Unit)));
        Assert.Equal(Coal, risk.FuelStop?.Fuel);
        Assert.Equal([new FuelShareResponse(Fast, 10), new FuelShareResponse(Slow, 5)], risk.FuelStop!.Shares);
        Assert.NotNull(risk.Position);
    }

    [Fact]
    public void A_fuel_stop_whose_belts_could_bring_just_what_is_needed_keeps_up()
    {
        VehiclePathsResult result = Stored.WithTheFlow(Bringing(toTheMine: 15).Build(), error: null);

        Assert.Equal((0, null), (FuelStops(result).Count, FuelStops(result).NotCheckedBecause));
    }

    [Theory]
    [InlineData(CouldBringUnreliable.UnknownBeltSpeed, "Not checked at Mine: its fuel comes only over belts whose speed isn't known, so they could bring more than was worked out.")]
    [InlineData(CouldBringUnreliable.MixedItems, "Not checked at Mine: a plain splitter on the way of its fuel carries mixed items, so its belts could bring more than was worked out.")]
    [InlineData(CouldBringUnreliable.NotSettled, "Not checked at Mine: the flow analysis didn't settle on the line that brings its fuel, so what its belts could bring is only approximate.")]
    public void A_fuel_stop_that_gets_too_little_by_an_unreliable_figure_is_not_checked(CouldBringUnreliable why, string because)
    {
        VehiclePathsResult result = Stored.WithTheFlow(Bringing(toTheMine: 14, why).Build(), error: null);

        Assert.Equal((0, because), (FuelStops(result).Count, FuelStops(result).NotCheckedBecause));
    }

    [Fact]
    public void A_fuel_stop_that_gets_enough_even_by_an_unreliable_figure_keeps_up()
    {
        VehiclePathsResult result = Stored.WithTheFlow(Bringing(toTheMine: 15, CouldBringUnreliable.UnknownBeltSpeed).Build(), error: null);

        Assert.Equal((0, null), (FuelStops(result).Count, FuelStops(result).NotCheckedBecause));
    }

    [Fact]
    public void A_fuel_stop_without_a_fuel_belt_gets_nothing()
    {
        VehiclePathsResult result = Stored.WithTheFlow(new TestAnalysis().CouldBring(Smelter, Coal, 60).Build(), error: null);

        VehicleRiskResult risk = Assert.Single(result.VehicleRisks.Risks, risk => risk.Kind == Kind.FuelStopCantKeepUp);
        Assert.Equal(0, Assert.Single(risk.Numbers, number => number.Name == "the belts could bring").Value);
    }

    [Fact]
    public void The_fuel_stops_come_in_the_order_of_their_kind_among_the_other_risks()
    {
        VehiclePathsResult result = Stored.WithTheFlow(Bringing(toTheMine: 14).Build(), error: null);

        Assert.Equal([Kind.NotEnoughStations, Kind.NoFuelOnTheRoute, Kind.FuelStopCantKeepUp], result.VehicleRisks.Risks.Select(risk => risk.Kind));
        Assert.Equal(1, FuelStops(result).Count);
        Assert.Equal([2, 1, 1], new[] { Lost, Fast, Slow }.Select(id => result.Vehicles.Single(vehicle => vehicle.Id == id).RiskIndexes.Count));
        Assert.Equal(2, Assert.Single(result.Vehicles.Single(vehicle => vehicle.Id == Slow).RiskIndexes));
    }

    [Fact]
    public void Until_the_flow_analysis_is_ready_only_the_fuel_stops_are_not_checked()
    {
        Assert.Same(Stored, Stored.WithTheFlow(analysis: null, error: null));
        Assert.Equal("Not checked: the flow analysis is still being worked out.", FuelStops(Stored).NotCheckedBecause);
        Assert.All(Stored.VehicleRisks.Kinds, kind => Assert.Equal(kind.Kind == Kind.FuelStopCantKeepUp, kind.NotCheckedBecause is not null));
        Assert.Equal([Kind.NotEnoughStations, Kind.NoFuelOnTheRoute], Stored.VehicleRisks.Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void When_the_flow_analysis_failed_the_fuel_stops_say_why_and_the_other_risks_stay()
    {
        VehiclePathsResult result = Stored.WithTheFlow(analysis: null, error: "The solver gave up.");

        Assert.Equal("Not checked: the flow analysis failed. The solver gave up.", FuelStops(result).NotCheckedBecause);
        Assert.Equal(Stored.VehicleRisks.Risks.Select(risk => risk.Kind), result.VehicleRisks.Risks.Select(risk => risk.Kind));
    }

    [Fact]
    public void The_answer_is_not_complete_until_the_flow_analysis_is_ready_or_failed()
    {
        Assert.True(VehiclesResponse.From(Stored.WithTheFlow(analysis: null, error: null)).FlowAnalysisPending);
        Assert.False(VehiclesResponse.From(Stored.WithTheFlow(Bringing(toTheMine: 14).Build(), error: null)).FlowAnalysisPending);
        Assert.False(VehiclesResponse.From(Stored.WithTheFlow(analysis: null, error: "The solver gave up.")).FlowAnalysisPending);
    }

    [Theory]
    [InlineData(19, true, "Not checked at Mine, Smelter: the snapshot doesn't hold the energy of the fuel of a vehicle that stops there. Import the game file and then the save again to check it.")]
    [InlineData(18, false, "Not checked at Mine, Smelter: the snapshot doesn't hold the fuel at one of the stops of a vehicle that stops there. Import the save again to check it.")]
    public void An_older_snapshots_fuel_stops_say_what_it_doesnt_hold(int version, bool holdsTheFuelAtTheStations, string because)
    {
        SnapshotDocument world = World();
        SnapshotDocument older = SnapshotDocument.FromJson((world with
        {
            Version = version,
            VehiclePaths = world.VehiclePaths! with
            {
                FuelMegajoules = null,
                Stations = [.. world.VehiclePaths.Stations.Select(station => holdsTheFuelAtTheStations ? station : station with { Fuel = null })],
            },
        }).ToJson());

        VehiclePathsResult result = VehiclePathsResult.Compute(VehiclePathsDocument.From(older)).WithTheFlow(Bringing(toTheMine: 0).Build(), error: null);

        Assert.Equal((0, because), (FuelStops(result).Count, FuelStops(result).NotCheckedBecause));
    }

    [Fact]
    public void A_snapshot_without_vehicle_paths_stays_not_checked_as_a_whole()
    {
        VehiclePathsResult withoutPaths = VehiclePathsResult.Compute(VehiclePathsDocument.From(World() with { VehiclePaths = null }));

        Assert.False(withoutPaths.FlowAnalysisPending);
        Assert.Same(withoutPaths, withoutPaths.WithTheFlow(Bringing(toTheMine: 0).Build(), error: null));
    }

    private static SnapshotDocument World()
    {
        static BuildableId Dock(string station) => BuildableId.Of(station + "_dock");
        static VehiclePath Path(string name, string from, string to, double virtualMetres) => new(
            BuildableId.Of(TestWorldSnapshot.Id(name)), Domain.VehiclePaths.VehiclePathType.Universal, Dock(from), Dock(to),
            [new PathVerdict(Domain.VehiclePaths.VehicleType.Truck, "Valid", virtualMetres)], [], Legacy: false, [], BlockCount: 1);
        static TruckStation Station(string id, string name, StationFuel fuel, params StationRecord[] records) =>
            new(BuildableId.Of(id), name, Dock(id), Unloads: false, Fluid: false, new PointInMetres(0, 0, 0)) { Fuel = fuel, Records = records };
        static Vehicle Truck(string id, string name, params string[] stations) =>
            new(BuildableId.Of(id), Domain.VehiclePaths.VehicleType.Truck, name, [.. stations.Select(Dock)]) { Fuel = ItemId.Of(Coal) };
        StationFuel coal = new([ItemId.Of(Coal)], Belt: null);
        var saved = new SavedWorld(new SaveInfo("Trucks", 517554, new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc)), [], [], [])
        {
            VehiclePaths = new SavedVehiclePaths(
                [Path("there", Mine, Smelter, 700), Path("back", Smelter, Mine, 500)],
                [
                    Station(
                        Mine, "Mine", coal,
                        new StationRecord(BuildableId.Of(Fast), 0, 60, EverRefuelled: true), new StationRecord(BuildableId.Of(Slow), 0, 120, EverRefuelled: true)),
                    Station(Smelter, "Smelter", coal),
                    Station(Foundry, "Foundry", new StationFuel([], Belt: null)),
                ],
                [Truck(Fast, "Fast", Mine, Smelter), Truck(Slow, "Slow", Mine, Smelter), Truck(Lost, "Lost", Foundry)]),
        };
        return SnapshotDocument.FromJson(SnapshotDocument.Create(saved, TestWorldSnapshot.Catalog).ToJson());
    }
}
