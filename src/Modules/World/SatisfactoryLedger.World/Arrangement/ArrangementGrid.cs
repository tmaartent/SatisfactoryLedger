using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Domain.Arrangement;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangementGrid(double OriginX, double OriginY, double PitchX, double PitchY, double RoadX, double RoadY)
{
    public static ArrangementGrid Of(double originX, double originY, ArrangementSettings settings) => settings.Footprints
        ? new(originX, originY, BeltFloor.FoundationMetres * 100, BeltFloor.FoundationMetres * 100, 0, 0)
        : new(
        originX,
        originY,
        (settings.PlotWidthMetres + settings.RoadXMetres) * 100,
        (settings.PlotDepthMetres + settings.RoadYMetres) * 100,
        settings.RoadXMetres * 100,
        settings.RoadYMetres * 100);

    public (double X, double Y) CellOf(double x, double y) => ((x - OriginX) / PitchX, (y - OriginY) / PitchY);

    public WorldRectangle WorldOf(GridRectangleDocument plots) => new(
        OriginX + (plots.X * PitchX),
        OriginY + (plots.Y * PitchY),
        OriginX + ((plots.X + plots.Width) * PitchX) - RoadX,
        OriginY + ((plots.Y + plots.Depth) * PitchY) - RoadY);

    public WorldPoint WorldOf(FloorSquareDocument square, BeltFloor floor) => new(
        OriginX + ((square.X + 0.5) * PitchX / floor.SquaresPerPlotX),
        OriginY + ((square.Y + 0.5) * PitchY / floor.SquaresPerPlotY));

    public (int Width, int Depth) PlotsIn(double width, double depth) =>
        (Math.Max(1, (int)Math.Floor((width + RoadX) / PitchX)), Math.Max(1, (int)Math.Floor((depth + RoadY) / PitchY)));

    public GridRectangle PlotOf(IReadOnlyCollection<(double X, double Y)> outline)
    {
        (double minX, double minY, double maxX, double maxY) = Bounds(outline);
        (double x, double y) = CellOf((minX + maxX) / 2, (minY + maxY) / 2);
        return new GridRectangle((int)Math.Floor(x), (int)Math.Floor(y), 1, 1);
    }

    public GridRectangle SquaresTouching(IReadOnlyCollection<(double X, double Y)> outline, BeltFloor floor)
    {
        (double minX, double minY, double maxX, double maxY) = Bounds(outline);
        (double sizeX, double sizeY) = (PitchX / floor.SquaresPerPlotX, PitchY / floor.SquaresPerPlotY);
        int x = (int)Math.Floor((minX - OriginX) / sizeX);
        int y = (int)Math.Floor((minY - OriginY) / sizeY);
        return new GridRectangle(
            x, y, Math.Max(1, (int)Math.Ceiling((maxX - OriginX) / sizeX) - x), Math.Max(1, (int)Math.Ceiling((maxY - OriginY) / sizeY) - y));
    }

    public GridRectangle PlotsTouching(IReadOnlyCollection<(double X, double Y)> outline)
    {
        (double minX, double minY, double maxX, double maxY) = Bounds(outline);
        (double x0, double y0) = CellOf(minX, minY);
        (double x1, double y1) = CellOf(maxX, maxY);
        int x = (int)Math.Floor(x0);
        int y = (int)Math.Floor(y0);
        return new GridRectangle(x, y, Math.Max(1, (int)Math.Ceiling(x1) - x), Math.Max(1, (int)Math.Ceiling(y1) - y));
    }

    private static (double MinX, double MinY, double MaxX, double MaxY) Bounds(IReadOnlyCollection<(double X, double Y)> points) =>
        (points.Min(point => point.X), points.Min(point => point.Y), points.Max(point => point.X), points.Max(point => point.Y));
}
