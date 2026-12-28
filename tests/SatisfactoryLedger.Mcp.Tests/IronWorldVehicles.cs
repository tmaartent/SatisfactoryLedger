namespace SatisfactoryLedger.Mcp.Tests;

internal static partial class IronWorld
{
    public const string VehiclePathDesignRisksPath = $"/api/v1/world/snapshots/{Newest}/vehicle-path-design-risks";

    public const string VehiclesPath = $"/api/v1/world/snapshots/{Newest}/vehicles";

    private static readonly object CoalYard = VehicleStop("node-1", "station-1", "Coal Yard");

    private static readonly object SteelYard = VehicleStop("node-2", "station-2", "Steel Yard");

    private static readonly object NoStation = VehicleStop("node-3", station: null, name: null);

    private static void VehiclePathDesign(FakeLedgerApi api) => api.Answer(VehiclePathDesignRisksPath, new
    {
        risks = new[]
        {
            VehiclePathDesignRisk("stationOffThePaths", [Number("nearest path node", 12.5, "m")], station: "Depot"),
            VehiclePathDesignRisk("deadEnd", [], nearestStation: new { name = "Coal Yard", metres = 120.2 }),
            VehiclePathDesignRisk("deadEnd", [], unused: true),
        },
        kinds = new[]
        {
            Kind("stationOffThePaths", [], "Station off the paths", "stopsVehicles"),
            Kind("deadEnd", [], "Dead end", "stopsVehicles"),
        },
        notCheckedBecause = (string?)null,
    });

    public static FakeLedgerApi WithOnlyUnnamedVehicles()
    {
        FakeLedgerApi api = Api();
        api.Answer(VehiclesPath, VehiclesWith([Vehicle("v-1", "", [CoalYard, SteelYard]), Vehicle("v-2", "", [CoalYard, SteelYard])], kinds: []));
        return api;
    }

    private static void Vehicles(FakeLedgerApi api)
    {
        object noWay = VehicleRisk("stationUnreachable", ["v-1", "v-2"], CoalYard, SteelYard);
        object waitCycle = VehicleRisk(
            "waitCycleAtIntersections", ["v-1", "v-2"], from: null, CoalYard,
            waits: [Wait(CoalYard, "v-1"), Wait(SteelYard, "v-2")]);
        object throughPath = VehicleRisk("stationOnThroughPath", ["v-1", "v-2"], from: null, SteelYard, docking: ["v-1"], heldUp: ["v-2"]);
        object cantKeepUp = VehicleRisk(
            "fuelStopCantKeepUp", ["v-1"], from: null, CoalYard,
            numbers: [Number("needed", 7.5, "items/min"), Number("the belts could bring", 3, "items/min")],
            fuelStop: new { fuel = "Desc_Coal_C", shares = new[] { new { vehicle = "v-1", perMinute = 7.5 } } });
        api.Answer(VehiclesPath, VehiclesWith(
            [
                Vehicle("v-1", "Coal Truck", [CoalYard, SteelYard], VehicleRisk("noFuelOnTheRoute", ["v-1"], from: null, CoalYard, routeStops: [CoalYard, SteelYard]), noWay, waitCycle, throughPath, cantKeepUp),
                TractorThatCannotDrive("v-2", "Plate Tractor", noWay, waitCycle, throughPath),
                Vehicle("v-3", "", [], VehicleRisk("notEnoughStations", ["v-3"], from: null, NoStation)),
            ],
            kinds:
            [
                Kind("notEnoughStations", [], "Not enough stations", "stopsTheVehicle"),
                Kind("stationUnreachable", [], "Station unreachable", "stopsTheVehicle"),
                Kind("noFuelOnTheRoute", [], "No fuel on the route", "stopsTheVehicle"),
                Kind(
                    "fuelStopCantKeepUp", [], "Fuel stop can't keep up", "stopsLaterOrCanLock",
                    notCheckedBecause: "Not checked at Oil Yard: a plain splitter on the way of its fuel carries mixed items."),
                Kind("waitCycleAtIntersections", [], "Wait cycle at intersections", "stopsLaterOrCanLock"),
                Kind("stationOnThroughPath", [], "Station on a through path", "delays"),
            ]));
    }

    private static object VehiclesWith(RiskHolder[] vehicles, object[] kinds)
    {
        (object[] answered, object[] vehicleRisks) = RiskHolder.Answered(vehicles);
        return new
        {
            holdsVehiclePaths = true,
            vehicles = answered,
            vehicleRisks,
            vehicleRiskKinds = kinds,
            vehicleRisksNotCheckedBecause = (string?)null,
            flowAnalysisPending = false,
        };
    }

    private static object VehiclePathDesignRisk(
        string kind, object[] numbers, string? station = null, object? nearestStation = null, bool unused = false) => new
        {
            kind,
            sitsAt = "node-9",
            paths = new[] { "path-9" },
            position = new { x = 60, y = 70, z = 8 },
            numbers,
            unused,
            station,
            way = station is null ? "onlyArrive" : null,
            nearestStation,
        };

    private static object VehicleStop(string node, string? station, string? name) => new { node, station, name, fluid = station is null ? (bool?)null : false };

    private static object Wait(object stop, params string[] vehicles) => new { stop, vehicles };

    private static RiskHolder Vehicle(string id, string name, object[] stops, params object[] risks) => new(risks, riskIndexes => new
    {
        id,
        type = "truck",
        typeName = "Truck",
        name,
        error = (string?)null,
        fuel = "Desc_Coal_C",
        stops,
        legs = stops.Length == 0 ? [] : new[] { VehicleLeg(stops[0], stops[1], 310.5), VehicleLeg(stops[1], stops[0], 290) },
        routeLengthMetres = stops.Length == 0 ? (double?)null : 600.5,
        roundTripSeconds = stops.Length == 0 ? (double?)null : 95.5,
        refuelsAt = stops.Length == 0 ? [] : new[] { CoalYard },
        riskIndexes,
    });

    private static RiskHolder TractorThatCannotDrive(string id, string name, params object[] risks) => new(risks, riskIndexes => new
    {
        id,
        type = "tractor",
        typeName = "Tractor",
        name,
        error = "Unable to reach station",
        fuel = (string?)null,
        stops = new[] { CoalYard, SteelYard, NoStation },
        legs = new[]
        {
            VehicleLeg(CoalYard, SteelYard, lengthMetres: null, "noWay", "no path"),
            VehicleLeg(SteelYard, NoStation, lengthMetres: null, "tie", "two routes of equal length, so not predicted"),
            VehicleLeg(NoStation, CoalYard, 45),
        },
        routeLengthMetres = (double?)null,
        roundTripSeconds = (double?)null,
        refuelsAt = Array.Empty<object>(),
        riskIndexes,
    });

    private static object VehicleLeg(object from, object to, double? lengthMetres, string? problem = null, string? problemText = null) =>
        new { from, to, paths = new[] { "path-9" }, lengthMetres, problem, problemText };

    private static object VehicleRisk(
        string kind, string[] vehicles, object? from, object stop, object[]? routeStops = null, object[]? waits = null, string[]? docking = null, string[]? heldUp = null, object[]? numbers = null, object? fuelStop = null) => new
        {
            kind,
            vehicles,
            sitsAt = "station-1",
            from,
            stop,
            routeStops = routeStops ?? [],
            position = new { x = 90.5, y = 70, z = 8 },
            numbers = numbers ?? [],
            fluidStation = (bool?)null,
            waits = waits ?? [],
            docking = docking ?? [],
            heldUp = heldUp ?? [],
            fuelStop,
        };
}
