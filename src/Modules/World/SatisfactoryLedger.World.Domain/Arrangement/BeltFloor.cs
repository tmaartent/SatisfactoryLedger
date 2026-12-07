namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record BeltFloor(int SquaresPerPlotX, int SquaresPerPlotY, int RoadSquaresX, int RoadSquaresY, int Levels)
{
    public const double FoundationMetres = 8;
    private const double LevelMetres = 2;
    private const double LiftFromMetres = 4;

    public static BeltFloor Of(double plotWidthMetres, double plotDepthMetres, double roadXMetres, double roadYMetres, double ceilingMetres)
    {
        int perX = Math.Max(1, Foundations(plotWidthMetres + roadXMetres));
        int perY = Math.Max(1, Foundations(plotDepthMetres + roadYMetres));
        return new BeltFloor(
            perX,
            perY,
            Math.Clamp(Foundations(roadXMetres), 0, perX - 1),
            Math.Clamp(Foundations(roadYMetres), 0, perY - 1),
            Math.Max(1, (int)Math.Floor(ceilingMetres / LevelMetres)));
    }

    public static double HeightOf(int level) => level * LevelMetres;

    public static int LevelsUsed(IEnumerable<IReadOnlyList<int>> belts) =>
        belts.SelectMany(levels => levels).DefaultIfEmpty(-1).Max() + 1;

    public static bool ClimbNeedsLift(int levels) => Math.Abs(levels) * LevelMetres >= LiftFromMetres;

    public GridRectangle SquaresOf(GridRectangle plots) =>
        new(plots.X * SquaresPerPlotX, plots.Y * SquaresPerPlotY, plots.Width * SquaresPerPlotX, plots.Depth * SquaresPerPlotY);

    public GridRectangle SquaresUnder(GridRectangle plots) => new(
        plots.X * SquaresPerPlotX,
        plots.Y * SquaresPerPlotY,
        (plots.Width * SquaresPerPlotX) - RoadSquaresX,
        (plots.Depth * SquaresPerPlotY) - RoadSquaresY);

    public static int Foundations(double metres) => (int)Math.Round(metres / FoundationMetres, MidpointRounding.AwayFromZero);
}
