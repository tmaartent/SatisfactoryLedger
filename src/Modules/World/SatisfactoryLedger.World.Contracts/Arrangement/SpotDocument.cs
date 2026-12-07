namespace SatisfactoryLedger.World.Contracts.Arrangement;

public sealed record SpotDocument(
    string Id, GridRectangleDocument Squares, GridRectangleDocument? Entry = null, IReadOnlyList<WayPointDocument>? Way = null);
