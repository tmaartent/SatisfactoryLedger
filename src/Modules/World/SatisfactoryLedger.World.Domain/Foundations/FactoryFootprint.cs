namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class FactoryFootprint
{
    private const double SideOfASquare = 200;

    private readonly int west;

    private readonly int north;

    private readonly int along;

    private readonly int deep;

    private readonly GroundInside inside;

    public FactoryFootprint(IEnumerable<StandingMachine> machines)
    {
        Outline = new GroundCovered(AroundAll([.. machines.SelectMany(machine => machine.Footprint).Distinct().Order()]));
        (west, north) = (SquareOf(Outline.West), SquareOf(Outline.North));
        (along, deep) = (SquareOf(Outline.East) - west + 1, SquareOf(Outline.South) - north + 1);
        inside = new GroundInside(along * deep);
        foreach ((int square, double x, double y) in SquaresUnder(Outline))
        {
            if (Outline.Covers(x, y))
            {
                inside.Add(square);
            }
        }
    }

    public GroundCovered Outline { get; }

    public bool Covers(double x, double y) =>
        SquareOf(x) - west is var column && column >= 0 && column < along
        && SquareOf(y) - north is var row && row >= 0 && row < deep
        && inside.Holds((row * along) + column);

    public GroundInside InsideOf(IEnumerable<SlabPart> parts)
    {
        var ground = new GroundInside(along * deep);
        foreach (SlabPart part in parts)
        {
            foreach ((int square, double x, double y) in SquaresUnder(part.Ground))
            {
                if (inside.Holds(square) && part.Ground.Covers(x, y))
                {
                    ground.Add(square);
                }
            }
        }

        return ground;
    }

    private IEnumerable<(int Square, double X, double Y)> SquaresUnder(GroundCovered ground)
    {
        for (int row = Math.Max(0, SquareOf(ground.North) - north); row <= Math.Min(deep - 1, SquareOf(ground.South) - north); row++)
        {
            for (int column = Math.Max(0, SquareOf(ground.West) - west); column <= Math.Min(along - 1, SquareOf(ground.East) - west); column++)
            {
                yield return ((row * along) + column, MiddleOf(west + column), MiddleOf(north + row));
            }
        }
    }

    private static int SquareOf(double place) => (int)Math.Floor(place / SideOfASquare);

    private static double MiddleOf(int square) => (square + 0.5) * SideOfASquare;

    private static List<(double X, double Y)> AroundAll(IReadOnlyList<(double X, double Y)> fromWestToEast) =>
        [.. HalfAround(fromWestToEast), .. HalfAround(fromWestToEast.Reverse())];

    private static List<(double X, double Y)> HalfAround(IEnumerable<(double X, double Y)> corners)
    {
        List<(double X, double Y)> around = [];
        foreach ((double X, double Y) corner in corners)
        {
            while (around.Count >= 2 && !TurnsLeft(around[^2], around[^1], corner))
            {
                around.RemoveAt(around.Count - 1);
            }

            around.Add(corner);
        }

        return around[..^1];
    }

    private static bool TurnsLeft((double X, double Y) from, (double X, double Y) by, (double X, double Y) to) =>
        ((by.X - from.X) * (to.Y - from.Y)) - ((by.Y - from.Y) * (to.X - from.X)) > 0;
}
