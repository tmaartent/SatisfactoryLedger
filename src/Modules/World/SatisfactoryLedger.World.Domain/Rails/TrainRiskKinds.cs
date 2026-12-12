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
            "\"No path\" / \"Station unreachable\": no track leads from the stop before to this stop the way the train can drive, as for a train with one locomotive at a dead-end station.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.StationUnreachableWithSignals => new(
            "Station unreachable with signals",
            "\"Station unreachable with signals\": the only way to this stop passes a signal from behind, which a train may not do.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.InvalidLocomotivePlacement => new(
            "Invalid locomotive placement",
            "\"Invalid locomotive placement\": neither end of the train is a locomotive facing away from the rest of it, so it can't drive itself.",
            GameError,
            TrainRiskOrder.TrainErrors,
            GameErrorLink),
        TrainRiskKind.WaitCycle => new(
            "Wait cycle",
            "These blocks lead each into the next and back to the first, and each block has a train of its own that may stop there waiting for the next one, so once each of them is there, every train waits for the block ahead for ever.",
            "Satisfactory Wiki, Train Signals: Advanced description",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Advanced_description")),
        TrainRiskKind.DoesNotFitAfterPathSignal => new(
            "Train doesn't fit after a path signal",
            "The room after the block signal that ends the path blocks is shorter than the train, so stopped there its tail holds the junction for every train that needs it.",
            "Satisfactory Wiki, Train Signals: Path Signal",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Path_Signal")),
        TrainRiskKind.DoesNotFitInPassingLane => new(
            "Train doesn't fit in a passing lane",
            "The train is longer than its side of the passing lane, so waiting there for the oncoming train its tail blocks the single track that train needs.",
            "Satisfactory Wiki, Train Signals: Tracks",
            TrainRiskOrder.CanLock,
            Wiki("Train_Signals", "Tracks")),
        TrainRiskKind.LongerThanItsPlatforms => new(
            "Longer than its platforms",
            "The train is longer than the train station and its platforms together, so the wagons past them aren't loaded or unloaded.",
            "Satisfactory Wiki, Train Station",
            TrainRiskOrder.WorksBadly,
            Wiki("Train_Station", "Usage")),
        TrainRiskKind.TrainStationOnAThroughLine => new(
            "Train station on a through line",
            "Other trains' routes pass through this train station, so they wait behind a train while it loads or unloads here.",
            "Satisfactory Wiki, Train Station",
            TrainRiskOrder.Minor,
            Wiki("Train_Station", "Usage")),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A train risk kind without its row."),
    };

    private static Uri Wiki(string page, string section) => new($"https://satisfactory.wiki.gg/wiki/{page}#{section}");
}
