using System.Net;

namespace SatisfactoryLedger.Mcp.Tests;

internal static partial class IronWorld
{
    public const string RailsPath = $"/api/v1/world/snapshots/{Newest}/rails";

    public static FakeLedgerApi WithTrainRisksPending()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailsPath, new { status = "pending" }, HttpStatusCode.Accepted);
        return api;
    }

    public static FakeLedgerApi WithTrainRisksFailed()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailsPath, new { title = "The rails couldn't be worked out.", status = 500, detail = "A track joins itself." }, HttpStatusCode.InternalServerError);
        return api;
    }

    public static FakeLedgerApi WithManyTrainsTooLong(int trains)
    {
        FakeLedgerApi api = Api();
        object[] tooLong = [.. Enumerable.Range(1, trains).Select(n => Train($"t-{n}", $"Train {n}", TooLong($"t-{n}")))];
        api.Answer(RailsPath, RailsWith(tooLong, new() { ["longerThanItsPlatforms"] = trains }));
        return api;
    }

    public static FakeLedgerApi WithTrainsNotRead()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailsPath, RailsWith([], [], notChecked: "The snapshot doesn't hold its trains: import the save again to check this."));
        return api;
    }

    private static void Rails(FakeLedgerApi api)
    {
        object waitCycle = Risk(
            "waitCycle", ["t-2", "t-3"], from: null, to: null, site: "blocks", position: null,
            numbers: [Number("block(s)", 3, null), Number("train(s)", 2, null)]);
        object throughLine = Risk(
            "trainStationOnAThroughLine", ["t-1", "t-2"], CoalMine, SteelWorks, "station", (30, 40, 5), numbers: [], heldUp: ["t-2"]);
        api.Answer(RailsPath, RailsWith(
            [
                Train("t-1", "Iron Express", TooLong("t-1"), throughLine),
                Train("t-2", "Coal Runner", waitCycle, throughLine),
                Train(
                    "t-3", "Ore Hauler", [CoalMine, SteelWorks, null], legs: [],
                    [
                        UnpredictableLeg(CoalMine, SteelWorks, "equalRoutes"),
                        UnpredictableLeg(SteelWorks, null, "noTrainStation"),
                        UnpredictableLeg(SteelWorks, CoalMine, "noWay"),
                    ],
                    [waitCycle]),
            ],
            new() { ["waitCycle"] = 1, ["longerThanItsPlatforms"] = 1, ["trainStationOnAThroughLine"] = 1 }));
    }

    private static readonly object CoalMine = new { station = "s-1", name = "Coal Mine" };

    private static readonly object SteelWorks = new { station = "s-2", name = "Steel Works" };

    private static object TooLong(string train) => Risk(
        "longerThanItsPlatforms", [train], CoalMine, SteelWorks, "station", (100.5, 200, 10),
        numbers: [Number("train length", 120.5, "m"), Number("station length", 80, "m")]);

    private static object RailsWith(object[] trains, Dictionary<string, int> counts, string? notChecked = null) => new
    {
        holdsRails = true,
        tracks = Array.Empty<object>(),
        switches = Array.Empty<object>(),
        trains,
        trainRiskKinds = new[]
        {
            Kind("noPath", counts, "No path", "trainErrors"),
            Kind("stationUnreachableWithSignals", counts, "A station it can't reach past the signals", "trainErrors"),
            Kind("invalidLocomotivePlacement", counts, "Locomotives placed wrong", "trainErrors"),
            Kind("waitCycle", counts, "Trains waiting for each other", "canLock"),
            Kind("doesNotFitAfterPathSignal", counts, "No room after a path signal", "canLock", notCheckedBecause: "The snapshot doesn't say how long the cars are."),
            Kind("doesNotFitInPassingLane", counts, "No room in a passing lane", "canLock"),
            Kind("longerThanItsPlatforms", counts, "Longer than its platforms", "worksBadly"),
            Kind("trainStationOnAThroughLine", counts, "A station on a through line", "minor"),
        },
        trainRisksNotCheckedBecause = notChecked,
    };

    private static object Train(string id, string name, params object[] risks) =>
        Train(id, name, [CoalMine, SteelWorks], [Leg(CoalMine, SteelWorks, 812.5), Leg(SteelWorks, CoalMine, 790)], [], risks);

    private static object Train(string id, string name, object?[] stops, object[] legs, object[] unpredictableLegs, object[] risks) => new
    {
        id,
        name,
        length = 120.5,
        twoHeaded = true,
        cars = new[]
        {
            new { id = id + "-1", kind = "locomotive", facesBackwards = false },
            new { id = id + "-2", kind = "freightWagon", facesBackwards = false },
            new { id = id + "-3", kind = "freightWagon", facesBackwards = false },
            new { id = id + "-4", kind = "locomotive", facesBackwards = true },
        },
        stops = stops.Select(trainStation => new { trainStation }),
        legs,
        unpredictableLegs,
        risks,
        riskCount = risks.Length,
    };

    private static object Leg(object from, object to, double lengthMetres) =>
        new { from, to, tracks = new[] { "track-7" }, blocks = new[] { 4 }, lengthMetres };

    private static object UnpredictableLeg(object? from, object? to, string why) => new { from, to, why };

    private static object Risk(
        string kind, string[] trains, object? from, object? to, string site, (double X, double Y, double Z)? position, object[] numbers, string[]? heldUp = null) => new
    {
        kind,
        trains,
        from,
        to,
        site,
        sitsAt = "s-2",
        tracks = new[] { "track-7" },
        position = position is { } at ? new { x = at.X, y = at.Y, z = at.Z } : null,
        numbers,
        heldUp = heldUp ?? [],
        standing = (object?)null,
    };

    private static object Number(string name, double value, string? unit) => new { name, value, unit };

    private static object Kind(string kind, Dictionary<string, int> counts, string title, string order, string? notCheckedBecause = null) => new
    {
        kind,
        title,
        summary = title + ".",
        source = "Satisfactory wiki",
        sourceUrl = "https://satisfactory.wiki.gg/wiki/Trains",
        order,
        count = counts.GetValueOrDefault(kind),
        notCheckedBecause,
    };
}
