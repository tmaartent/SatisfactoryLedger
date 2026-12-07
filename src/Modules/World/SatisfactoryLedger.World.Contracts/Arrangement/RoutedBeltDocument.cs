namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record RoutedBeltDocument(
    string From,
    string To,
    IReadOnlyList<FloorSquareDocument> Corners,
    bool LeavesFloor = false,
    bool Pipe = false,
    IReadOnlyList<int>? Levels = null,
    IReadOnlyList<FloorSquareDocument>? Lifts = null,
    int Index = 0,
    BeltLoadDocument? Load = null,
    bool StartsOnBelt = false,
    bool EndsOnBelt = false,
    IReadOnlyList<FloorSquareDocument>? LastResortCrossings = null);
