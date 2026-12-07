namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record RoutedBelt(
    string From,
    string To,
    IReadOnlyList<FloorSquare> Corners,
    bool LeavesFloor,
    bool Pipe,
    IReadOnlyList<int> Levels,
    int Index,
    IReadOnlyList<FloorSquare> LastResortCrossings,
    bool StartsOnBelt = false,
    bool EndsOnBelt = false)
{
    public IReadOnlyList<FloorSquare> Lifts =>
        [.. Enumerable.Range(1, Math.Max(0, Levels.Count - 1)).Where(run => BeltFloor.ClimbNeedsLift(Levels[run] - Levels[run - 1])).Select(run => Corners[run])];
}
