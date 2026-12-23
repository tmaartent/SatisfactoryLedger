using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.VehiclePaths;

using static SatisfactoryLedger.World.Tests.TruckTestWorld;

namespace SatisfactoryLedger.World.Tests;

[Trait("Rule", "BR-A30")]
public class TruckTestWorldVehicleRisksTests
{
    private static readonly IReadOnlyList<VehicleRisk> Risks = VehicleRisks.Find(Layout).Risks;

    private static string? StationAt(BuildableId? node) => node is null ? null : Layout.StationAt(node)?.Name;

    [Theory]
    [InlineData("E2 Wrong In")]
    [InlineData("Only explorer")]
    public void E2s_truck_and_the_truck_of_T3_and_T4_have_one_unreachable_station(string stop)
    {
        Vehicle truck = Assert.Single(Layout.Vehicles, vehicle => vehicle.Type == VehicleType.Truck && vehicle.Stops.Any(node => StationAt(node) == stop));

        VehicleRisk risk = Assert.Single(Risks, risk => risk.Vehicles.Contains(truck.Id));
        Assert.Equal((VehicleRiskKind.StationUnreachable, truck.Stops[^1], truck.Stops[0]), (risk.Kind, risk.From, risk.Stop));
    }

    [Fact]
    public void Only_E2_and_T3_and_T4_have_an_unreachable_station()
    {
        Assert.Equal(2, Risks.Count(risk => risk.Kind == VehicleRiskKind.StationUnreachable));
    }

    [Fact]
    public void B7s_fluid_truck_stops_at_two_solid_stations()
    {
        VehicleRisk[] incompatible = [.. Risks.Where(risk => risk.Kind == VehicleRiskKind.IncompatibleStation)];

        Assert.Equal([false, false], incompatible.Select(risk => risk.FluidStation!.Value));
        Vehicle b7 = Assert.Single(incompatible.Select(VehicleOf).Distinct());
        Assert.Equal(VehicleType.FluidTruck, b7.Type);
        Assert.Equal(b7.Stops.ToHashSet(), incompatible.Select(risk => risk.Stop!).ToHashSet());
    }

    [Fact]
    public void The_wrong_truck_of_E1_is_the_only_one_with_not_enough_stations()
    {
        Assert.Equal("E1 Wrong", VehicleOf(Assert.Single(Risks, risk => risk.Kind == VehicleRiskKind.NotEnoughStations)).Name);
    }

    [Fact]
    public void Only_the_vehicles_whose_truck_stations_are_all_without_fuel_have_no_fuel_on_the_route()
    {
        Vehicle[] withoutFuel = [.. Risks.Where(risk => risk.Kind == VehicleRiskKind.NoFuelOnTheRoute).Select(VehicleOf)];

        Assert.Equal(["B3 Through", "E1 Wrong", "f1"], withoutFuel.Select(vehicle => vehicle.Name).Where(name => !string.IsNullOrEmpty(name)).Order(StringComparer.Ordinal));
        Assert.Equal(VehicleType.FluidTruck, Assert.Single(withoutFuel, vehicle => string.IsNullOrEmpty(vehicle.Name)).Type);
    }

    [Fact]
    public void Only_B1s_two_loops_are_a_wait_cycle_at_intersections()
    {
        VehicleRisk b1 = Assert.Single(Risks, risk => risk.Kind == VehicleRiskKind.WaitCycleAtIntersections);

        Assert.Equal(["B1 WRONG IN LOOP 2", "B1 WRONG OUT LOOP 1"], b1.Waits.Select(wait => StationAt(wait.Stop)).Order(StringComparer.Ordinal));
        Assert.All(b1.Waits, wait => Assert.NotEmpty(wait.Vehicles));
    }

    [Fact]
    public void Only_B3s_middle_station_is_on_a_through_path()
    {
        VehicleRisk b3 = Assert.Single(Risks, risk => risk.Kind == VehicleRiskKind.StationOnThroughPath);

        Assert.Equal("B3 2", StationAt(b3.Stop));
        Assert.Equal([Vehicle("b3 sll").Id], b3.Docking);
        Assert.Equal([Vehicle("B3 Through").Id], b3.HeldUp);
    }

    [Theory]
    [InlineData("b2 in")]
    [InlineData("IO IN")]
    public void B2s_busy_crossing_and_IOs_route_make_no_vehicle_wait_for_ever(string station)
    {
        Vehicle[] stopping = [.. Layout.Vehicles.Where(vehicle => vehicle.Stops.Any(stop => StationAt(stop) == station))];

        Assert.NotEmpty(stopping);
        Assert.DoesNotContain(Risks, risk => risk.Vehicles.Intersect(stopping.Select(vehicle => vehicle.Id)).Any());
    }

    [Theory]
    [InlineData("IO")]
    [InlineData("E1")]
    [InlineData("R1")]
    [InlineData("r2")]
    public void A_working_route_has_no_vehicle_risk(string vehicle)
    {
        Assert.DoesNotContain(Risks, risk => risk.Vehicles.Contains(Vehicle(vehicle).Id));
    }

    [Fact]
    public void F1_would_need_24_78_coal_a_trip_if_its_stations_had_fuel()
    {
        Vehicle f1 = Vehicle("f1");
        VehiclePathLayout withFuel = new(Layout.Paths, [.. Layout.Stations.Select(station => station with { CanRefuel = true })], [f1]) { FuelMegajoules = Layout.FuelMegajoules };

        FuelNeed.Known[] needs = [.. FuelNeeds.Of(withFuel).Select(Assert.IsType<FuelNeed.Known>)];

        Assert.All(needs, need => Assert.Equal("Desc_Coal_C", need.Fuel.Id));
        double tripMinutes = (double)withFuel.RoundTripSecondsOf(f1)!.Value / 60;
        Assert.Equal(24.78, needs.Sum(need => need.PerMinute.ToDouble()) * tripMinutes, 2);
    }

    private static Vehicle VehicleOf(VehicleRisk risk) => Assert.Single(Layout.Vehicles, vehicle => vehicle.Id == Assert.Single(risk.Vehicles));
}
