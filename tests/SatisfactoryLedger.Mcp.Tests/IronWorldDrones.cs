namespace SatisfactoryLedger.Mcp.Tests;

internal static partial class IronWorld
{
    public const string DronesPath = $"/api/v1/world/snapshots/{Newest}/drones";

    private static readonly object PlaceOfAPort = new { x = 400.5, y = 20, z = 8 };

    private static readonly object PortFour = DronePort("port-4", "Port 4");

    private static readonly object CoalPort = DronePort("port-5", "Coal Port");

    private static readonly object OilPort = DronePort("port-6", "Oil Port");

    private static readonly object PortWithoutAName = DronePort("port-7", "");

    public static FakeLedgerApi WithDronesNotRead()
    {
        FakeLedgerApi api = Api();
        const string Reason = "The snapshot doesn't hold its drones: import the save again to check this.";
        api.Answer(DronesPath, DronesWith(holdsDrones: false, drones: [], ports: [], risks: [], crowdedNotChecked: null, notChecked: Reason));
        return api;
    }

    private static void Drones(FakeLedgerApi api) => api.Answer(DronesPath, DronesWith(
        holdsDrones: true,
        drones:
        [
            Drone("drone-1", PortFour, CoalPort, 0, 2),
            QueueingDrone("drone-2", OilPort, PortFour, 75.5, 2),
            Drone("drone-3", PortWithoutAName, pairedWith: null),
        ],
        ports:
        [
            Port("port-4", "Port 4", CoalPort, 812.5, canRefuel: true, based: [0], flyingIn: [1], queueing: [1]),
            Port("port-5", "Coal Port", pairedWith: null, flatDistanceMetres: null, canRefuel: false, based: [], flyingIn: [0], queueing: []),
            Port("port-6", "Oil Port", PortFour, 1500, canRefuel: false, based: [1], flyingIn: [], queueing: []),
            Port("port-7", "", pairedWith: null, flatDistanceMetres: null, canRefuel: true, based: [2], flyingIn: [], queueing: [], 1),
        ],
        risks:
        [
            new { kind = "nothingToCarry", port = PortFour, numbers = Array.Empty<object>() },
            new { kind = "droneWithoutPairing", port = PortWithoutAName, numbers = Array.Empty<object>() },
            new { kind = "crowdedPort", port = PortFour, numbers = new[] { Number("drones", 2, null), Number("dock busy", 130.5, "%") } },
        ],
        crowdedNotChecked: "Not checked at Oil Port: no fuel is known for the drone from Oil Port.",
        notChecked: null));

    private static object DronesWith(
        bool holdsDrones, object[] drones, object[] ports, object[] risks, string? crowdedNotChecked, string? notChecked) => new
        {
            holdsDrones,
            drones,
            ports,
            risks,
            riskKinds = new[]
            {
                Kind("droneWithoutPairing", [], "Drone without a pairing", "stopsTheDrone"),
                Kind("crowdedPort", [], "Crowded port", "delaysOrWastes", crowdedNotChecked),
                Kind("nothingToCarry", [], "Nothing to carry", "delaysOrWastes"),
            },
            risksNotCheckedBecause = notChecked,
        };

    private static object DronePort(string id, string name) => new { id, name, position = PlaceOfAPort };

    private static object Port(
        string id, string name, object? pairedWith, double? flatDistanceMetres, bool canRefuel, int[] based, int[] flyingIn, int[] queueing, params int[] riskIndexes) =>
        new { id, name, position = PlaceOfAPort, pairedWith, flatDistanceMetres, canRefuel, basedIndexes = based, flyingInIndexes = flyingIn, queueingIndexes = queueing, riskIndexes };

    private static object QueueingDrone(string id, object home, object pairedWith, double seconds, params int[] riskIndexes) =>
        new { id, home, pairedWith, queueing = new { port = pairedWith, seconds }, riskIndexes };

    private static object Drone(string id, object home, object? pairedWith, params int[] riskIndexes) =>
        new { id, home, pairedWith, queueing = (object?)null, riskIndexes };
}
