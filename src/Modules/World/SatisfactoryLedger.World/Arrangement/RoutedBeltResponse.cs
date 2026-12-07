namespace SatisfactoryLedger.World.Arrangement;

internal sealed record RoutedBeltResponse(
    string From,
    string To,
    IReadOnlyList<WorldPoint> Corners,
    bool LeavesFloor,
    bool Pipe,
    IReadOnlyList<double> Heights,
    IReadOnlyList<WorldPoint> Lifts,
    IReadOnlyList<int> Levels,
    string? Item,
    double? PerMinute,
    bool Injection,
    bool Overflow,
    bool StartsOnBelt,
    bool EndsOnBelt,
    IReadOnlyList<WorldPoint> LastResortCrossings);
