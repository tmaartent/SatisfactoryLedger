using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.Vehicles;

namespace SatisfactoryLedger.World.Tests;

public class VehiclesResultTests
{
    private static readonly Lazy<VehiclePathsResult> LazyResult = new(() => VehiclePathsResult.Compute(VehiclePathsDocument.From(TruckTestWorld.Document)));

    private static VehiclePathsResult Result => LazyResult.Value;

    private static VehicleResult Named(string name) => Assert.Single(Result.Vehicles, vehicle => vehicle.Name == name);

    private static string StationName(string? id) => Assert.Single(TruckTestWorld.Layout.Stations, station => station.Id.Id == id).Name;

    [Fact]
    public void Every_vehicle_that_drives_by_itself_is_in_the_result()
    {
        Assert.Equal(28, Result.Vehicles.Count);
    }

    [Fact]
    public void A_vehicle_keeps_its_stops_as_the_truck_stations_docking_there()
    {
        Assert.Equal(["f1 coal fuel limited", "far off station"], Named("f1").Stops.Select(stop => StationName(stop.Station)));
    }

    [Fact]
    public void A_stop_whose_truck_station_is_gone_has_no_name()
    {
        string gone = Named("f1").Stops[1].Station!;
        VehiclePathLayoutDocument paths = TruckTestWorld.Document.VehiclePaths!;
        var document = TruckTestWorld.Document with { VehiclePaths = paths with { Stations = [.. paths.Stations.Where(station => station.Id != gone)] } };

        VehicleResult f1 = Assert.Single(VehiclePathsResult.Compute(VehiclePathsDocument.From(document)).Vehicles, vehicle => vehicle.Name == "f1");

        Assert.Equal(["f1 coal fuel limited", null], f1.Stops.Select(stop => stop.Name));
        Assert.Null(f1.Stops[1].Fluid);
    }

    [Fact]
    public void A_stop_says_whether_its_truck_station_is_for_fluids()
    {
        VehicleResult[] fluidTrucks = [.. Result.Vehicles.Where(vehicle => vehicle.Type == VehicleType.FluidTruck)];

        Assert.Equal([false, false], Named("f1").Stops.Select(stop => stop.Fluid));
        Assert.Contains(fluidTrucks.SelectMany(vehicle => vehicle.Stops), stop => stop.Fluid == true);
    }

    [Fact]
    public void A_vehicle_keeps_its_route_leg_by_leg_and_its_length()
    {
        VehicleResult r1 = Named("R1");

        Assert.Equal([151.602, 256.507], r1.Legs.Select(leg => leg.LengthMetres));
        Assert.Equal(408.108, r1.RouteLengthMetres);
    }

    [Fact]
    public void A_vehicles_round_trip_is_its_time_between_docks()
    {
        Assert.Equal(166.2857m, Math.Round(Named("f1").RoundTripSeconds!.Value, 4));
    }

    [Fact]
    public void A_vehicle_refuels_at_the_stations_whose_records_say_it_refuelled_there()
    {
        VehicleResult f1 = Named("f1");

        Assert.Equal(("f1 coal fuel limited", f1.Stops[0]), (Assert.Single(f1.RefuelsAt).Name, f1.RefuelsAt[0]));
    }

    [Fact]
    public void A_saved_vehicle_error_is_kept_in_the_games_wording()
    {
        Assert.Equal("Too few stations", Named("E1 Wrong").Error);
    }

    [Fact]
    public void A_leg_with_no_way_keeps_why_and_no_length()
    {
        VehicleResult e2 = Assert.Single(Result.Vehicles, vehicle => vehicle.Stops.Any(stop => stop.Station is { } station && StationName(station) == "E2 Wrong In"));
        VehicleLegResult back = e2.Legs[1];

        Assert.Equal((VehicleLegProblem.NoWay, null, 0), (back.Problem, back.LengthMetres, back.Paths.Count));
        Assert.Equal((e2.Stops[1], e2.Stops[0]), (back.From, back.To));
        Assert.Null(e2.RouteLengthMetres);
    }

    [Fact]
    public void A_vehicle_points_at_its_risks_and_counts_them()
    {
        VehicleResult wrong = Named("E1 Wrong");

        VehicleRiskResult[] risks = [.. wrong.RiskIndexes.Select(index => Result.VehicleRisks.Risks[index])];
        Assert.Equal(2, wrong.RiskIndexes.Count);
        Assert.Equal([VehicleRiskKind.NotEnoughStations, VehicleRiskKind.NoFuelOnTheRoute], risks.Select(risk => risk.Kind));
        Assert.All(risks, risk => Assert.Equal(wrong.Id, Assert.Single(risk.Vehicles)));
        Assert.Equal(wrong.Stops, risks[1].RouteStops);
    }

    [Fact]
    public void A_vehicle_without_risks_counts_none()
    {
        Assert.Empty(Named("IO").RiskIndexes);
    }

    [Fact]
    public void An_unreachable_station_keeps_the_stops_of_its_leg()
    {
        VehicleResult e2 = Assert.Single(Result.Vehicles, vehicle => vehicle.Stops.Any(stop => stop.Station is { } station && StationName(station) == "E2 Wrong In"));

        VehicleRiskResult risk = Result.VehicleRisks.Risks[Assert.Single(e2.RiskIndexes)];

        Assert.Equal((VehicleRiskKind.StationUnreachable, e2.Stops[1], e2.Stops[0]), (risk.Kind, risk.From, risk.Stop));
        Assert.Equal(e2.Stops[0].Station, risk.SitsAt);
        Assert.NotNull(risk.Position);
    }

    [Fact]
    public void A_snapshot_without_vehicle_paths_says_it_doesnt_hold_them()
    {
        VehiclePathsResult result = VehiclePathsResult.Compute(VehiclePathsDocument.From(TruckTestWorld.Document with { VehiclePaths = null }));

        Assert.Equal((false, 0), (result.HoldsVehiclePaths, result.Vehicles.Count));
        Assert.Equal("The snapshot doesn't hold the vehicle paths: import the save again to check this.", result.DesignRisks.NotCheckedBecause);
        Assert.Equal("The snapshot doesn't hold the vehicle paths: import the save again to check this.", result.VehicleRisks.NotCheckedBecause);
    }
}
