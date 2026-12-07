using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record MadeArrangement(
    ArrangementProblem Problem,
    ArrangementGrid Grid,
    IReadOnlyDictionary<string, GridRectangle> Spots,
    IReadOnlyDictionary<(string From, string To), IReadOnlyList<BeltLoadDocument>> Loads,
    IReadOnlyList<ItemSupplyDocument>? Supplies,
    IReadOnlyDictionary<string, SpotEntry> Entries)
{
    public ArrangementProblemDocument ToDocument(int seconds, BeltFloor floor)
    {
        ArgumentNullException.ThrowIfNull(floor);
        return new(
            [.. Problem.Factories.Select(factory => new ArrangedFactoryDocument(factory.Id, Document(factory.Now)))],
            [.. Problem.Fixed.Select(place => new FixedPlaceDocument(place.Id, Document(place.Space), place.Blocks))],
            [.. Problem.Links.Select(link => new ArrangementLinkDocument(
                link.From, link.To, link.Belts, link.WeightPercent, link.Pipes, Loads.GetValueOrDefault((link.From, link.To))))],
            Document(Problem.Area),
            Problem.GapX,
            Problem.GapY,
            Problem.Together,
            seconds,
            new BeltFloorDocument(floor.SquaresPerPlotX, floor.SquaresPerPlotY, floor.RoadSquaresX, floor.RoadSquaresY, floor.Levels),
            [.. Spots.Select(spot => Entries.GetValueOrDefault(spot.Key) is { } entry
                ? new SpotDocument(spot.Key, Document(spot.Value), Document(entry.Squares), [.. entry.Way.Select(point => new WayPointDocument(point.X, point.Y, point.Z))])
                : new SpotDocument(spot.Key, Document(spot.Value)))],
            Supplies);
    }

    private static GridRectangleDocument Document(GridRectangle rectangle) => new(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Depth);
}
