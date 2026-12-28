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
        RiskHolder[] tooLong = [.. Enumerable.Range(1, trains).Select(n => Train($"t-{n}", $"Train {n}", TooLong($"t-{n}")))];
        api.Answer(RailsPath, RailsWith(tooLong, new() { ["longerThanItsPlatforms"] = trains }));
        return api;
    }

    public static FakeLedgerApi WithTrainsNotRead()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailsPath, RailsWith([], [], notChecked: "The snapshot doesn't hold its trains: import the save again to check this."));
        return api;
    }

    public static FakeLedgerApi WithTrainRisksAtOnePlaceOnOtherTracks()
    {
        FakeLedgerApi api = Api();
        object[] risks =
        [
            Risk("waitCycle", ["t-1", "t-2"], from: null, to: null, "blocks", position: null, numbers: [], track: "track-1"),
            Risk("waitCycle", ["t-1", "t-2"], from: null, to: null, "blocks", position: null, numbers: [], track: "track-2"),
            Risk("doesNotFitAfterPathSignal", ["t-1", "t-2"], CoalMine, SteelWorks, "signal", (1, 2, 3), numbers: [], track: "track-3"),
            Risk("doesNotFitAfterPathSignal", ["t-1", "t-2"], CoalMine, SteelWorks, "signal", (1, 2, 3), numbers: [], track: "track-4"),
        ];
        api.Answer(RailsPath, RailsWith([Train("t-1", "Iron Express", risks), Train("t-2", "Coal Runner", risks)], []));
        return api;
    }

    public static FakeLedgerApi WithTrainsThatSignalsOrTheirLocomotivesStop()
    {
        FakeLedgerApi api = Api();
        api.Answer(RailsPath, RailsWith(
            [
                Train(
                    "t-1", "Kept Off", [CoalMine, SteelWorks],
                    [
                        Leg(CoalMine, SteelWorks, 812.5),
                        Leg(
                            SteelWorks, CoalMine, 790, "stationUnreachableWithSignals",
                            "station unreachable with signals: there is a way, but the signals don't let the train take it"),
                    ],
                    [], []),
                Train(
                    "t-2", "Pushed", [CoalMine, SteelWorks], [],
                    [UnpredictableLeg(CoalMine, SteelWorks, "invalidLocomotivePlacement", "invalid locomotive placement: the train can't drive itself")], []),
            ],
            []));
        return api;
    }

    public static FakeLedgerApi WithTrainsAndStationsWithoutAName()
    {
        FakeLedgerApi api = Api();
        object unnamedStation = new { station = "s-9", name = "" };
        object waitCycle = Risk("waitCycle", ["t-1", "t-2"], from: null, to: null, "blocks", position: null, numbers: []);
        object throughLine = Risk(
            "trainStationOnAThroughLine", ["t-1", "t-2"], from: null, unnamedStation, "station", (30, 40, 5), numbers: [], heldUp: ["t-2"]);
        api.Answer(RailsPath, RailsWith([Train("t-1", "", waitCycle, throughLine), Train("t-2", "", waitCycle, throughLine)], []));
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
                        UnpredictableLeg(CoalMine, SteelWorks, "equalRoutes", "two routes of equal length, so not predicted"),
                        UnpredictableLeg(SteelWorks, null, "noTrainStation", "the train station is gone"),
                        UnpredictableLeg(SteelWorks, CoalMine, "noWay", "no path"),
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

    private static object RailsWith(RiskHolder[] trains, Dictionary<string, int> counts, string? notChecked = null)
    {
        (object[] answered, object[] trainRisks) = RiskHolder.Answered(trains);
        return RailsWith(answered, trainRisks, counts, notChecked);
    }

    private static object RailsWith(object[] trains, object[] trainRisks, Dictionary<string, int> counts, string? notChecked) => new
    {
        holdsRails = true,
        tracks = Array.Empty<object>(),
        switches = Array.Empty<object>(),
        trains,
        trainRisks,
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

    private static RiskHolder Train(string id, string name, params object[] risks) =>
        Train(id, name, [CoalMine, SteelWorks], [Leg(CoalMine, SteelWorks, 812.5), Leg(SteelWorks, CoalMine, 790)], [], risks);

    private static RiskHolder Train(string id, string name, object?[] stops, object[] legs, object[] unpredictableLegs, object[] risks) => new(risks, riskIndexes => new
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
        riskIndexes,
    });

    private static object Leg(object from, object to, double lengthMetres, string? problem = null, string? problemText = null) =>
        new { from, to, tracks = new[] { "track-7" }, blocks = new[] { 4 }, lengthMetres, problem, problemText };

    private static object UnpredictableLeg(object? from, object? to, string why, string whyText) => new { from, to, why, whyText };

    private static object Risk(
        string kind, string[] trains, object? from, object? to, string site, (double X, double Y, double Z)? position, object[] numbers, string[]? heldUp = null, string track = "track-7") => new
    {
        kind,
        trains,
        from,
        to,
        site,
        sitsAt = "s-2",
        tracks = new[] { track },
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
