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

    [Theory]
    [InlineData("IO")]
    [InlineData("E1")]
    [InlineData("R1")]
    [InlineData("r2")]
    public void A_working_route_has_no_vehicle_risk(string vehicle)
    {
        Assert.DoesNotContain(Risks, risk => risk.Vehicles.Contains(Vehicle(vehicle).Id));
    }

    private static Vehicle VehicleOf(VehicleRisk risk) => Assert.Single(Layout.Vehicles, vehicle => vehicle.Id == Assert.Single(risk.Vehicles));
}
