namespace SatisfactoryLedger.World.Domain.Rails;

public static class RailDesignRiskKinds
{
    public const string NotCheckedWithoutRails = "The snapshot doesn't hold the rails: import the save again to check this.";

    public static IReadOnlyList<RailDesignRiskKind> InOrder { get; } =
        [.. Enum.GetValues<RailDesignRiskKind>().OrderBy(kind => Of(kind).Order).ThenBy(kind => kind)];

    public static RailDesignRiskKindRow Of(RailDesignRiskKind kind) => kind switch
    {
        RailDesignRiskKind.DeadEnd => new(
            "A dead end",
            "A track end joined to nothing and closed by no buffer stop: a train can run onto it and has nowhere to go. Finish the track, or close it with a buffer stop.",
            "Satisfactory Wiki, Railway: Buffer stop",
            RailDesignRiskOrder.StopsTrains),
        RailDesignRiskKind.TrackEndsNotJoined => new(
            "Track ends not joined",
            "Two track ends lie within 1 m of each other but aren't joined: the track looks whole, but no train passes. Rebuild one so it snaps to the other.",
            "Satisfactory Wiki, Railway: Building",
            RailDesignRiskOrder.StopsTrains),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A rail design risk kind without its row."),
    };
}
