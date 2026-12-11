namespace SatisfactoryLedger.World.Domain.Rails;

public static class TrainRiskKinds
{
    public const string NotCheckedWithoutTrains = "The snapshot was read before trains were read: import the save again to check this.";

    private const string GameError = "The game's train error (Satisfactory Wiki, Electric Locomotive: Automation)";

    private static readonly Uri GameErrorLink = Wiki("Electric_Locomotive", "Automation");

    public static IReadOnlyList<TrainRiskKind> InOrder { get; } =
        [.. Enum.GetValues<TrainRiskKind>().OrderBy(kind => Of(kind).Order).ThenBy(kind => kind)];

    public static TrainRiskKindRow Of(TrainRiskKind kind) => kind switch
    {
        TrainRiskKind.NoPath => new(
            "No path",
            "\"No path\" / \"Station unreachable\": no track leads from the stop before to this stop the way the train can drive, so it stops. A train with one locomotive can't turn round at a dead-end station. Join the track, add a turning loop, or put a second locomotive at the other end, facing out.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.StationUnreachableWithSignals => new(
            "Station unreachable with signals",
            "\"Station unreachable with signals\": the only way to this stop passes a signal from behind, which a train may not do. Turn that signal round, or make it two-way.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.InvalidLocomotivePlacement => new(
            "Invalid locomotive placement",
            "\"Invalid locomotive placement\": neither end of the train is a locomotive facing away from the rest of it, so it can't drive itself. Put a locomotive at the front, facing forwards.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.WaitCycle => new(
            "Wait cycle",
            "These blocks lead from each into the next and back to the first, and at least as many trains drive through them as there are blocks: two trains meeting head-on, a ring filled with trains, or trains waiting in a circle across junctions. Once each block holds one, every train waits for the block ahead and none can move. Give the trains other routes, add a passing siding, or split the blocks with path signals.",
            "Satisfactory Wiki, Train Signals: Advanced description",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Advanced_description")),
        TrainRiskKind.TooLongAfterPathSignal => new(
            "Too long after a path signal",
            "The room from the block signal that ends the path blocks to the next place the train may stop is shorter than the train: stopped there, its tail stays in the junction and holds every train that needs it. Lengthen that block, or move the next signal further on.",
            "Satisfactory Wiki, Train Signals: Path Signal",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Path_Signal")),
        TrainRiskKind.PassingSidingTooShort => new(
            "Passing siding too short",
            "The room through the passing siding, from its entry to its exit signal, is shorter than the train: waiting there, its tail holds the single track the oncoming train needs. Lengthen the siding.",
            "Satisfactory Wiki, Train Signals: Tracks",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Tracks")),
        TrainRiskKind.LongerThanItsPlatforms => new(
            "Longer than its platforms",
            "The train is longer than the train station and its platforms together, so it can't stand at them whole: wagons past the platforms aren't loaded or unloaded, and its tail may stand out over the track behind. Add platforms, or shorten the train.",
            "Satisfactory Wiki, Train Station",
            TrainRiskOrder.WorksBadly,
            Wiki("Train_Station", "Usage")),
        TrainRiskKind.TrainStationOnAThroughLine => new(
            "Train station on a through line",
            "Other trains' routes pass through this train station, so they wait behind a train while it loads or unloads here. Move the station onto a siding off the line.",
            "Satisfactory Wiki, Train Station",
            TrainRiskOrder.Minor,
            Wiki("Train_Station", "Usage")),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A train risk kind without its row."),
    };

    private static Uri Wiki(string page, string section) => new($"https://satisfactory.wiki.gg/wiki/{page}#{section}");
}
