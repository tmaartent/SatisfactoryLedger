namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class GroundCovered(IReadOnlyList<(double X, double Y)> corners)
{
    public double West { get; } = corners.Min(corner => corner.X);

    public double East { get; } = corners.Max(corner => corner.X);

    public double North { get; } = corners.Min(corner => corner.Y);

    public double South { get; } = corners.Max(corner => corner.Y);

    public bool SharesMoreThan(double centimetres, GroundCovered other) =>
        Math.Min(East, other.East) - Math.Max(West, other.West) > centimetres
        && Math.Min(South, other.South) - Math.Max(North, other.North) > centimetres
        && !IsApartAlongASideOf(this, other, centimetres)
        && !IsApartAlongASideOf(other, this, centimetres);

    private static bool IsApartAlongASideOf(GroundCovered one, GroundCovered other, double centimetres)
    {
        foreach ((double x, double y) in one.AcrossItsSides())
        {
            (double from, double to) = one.ReachAlong(x, y);
            (double otherFrom, double otherTo) = other.ReachAlong(x, y);
            if (Math.Min(to, otherTo) - Math.Max(from, otherFrom) <= centimetres)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerable<(double X, double Y)> AcrossItsSides()
    {
        for (int side = 0; side < corners.Count; side++)
        {
            (double fromX, double fromY) = corners[side];
            (double toX, double toY) = corners[(side + 1) % corners.Count];
            double length = Math.Sqrt(((toX - fromX) * (toX - fromX)) + ((toY - fromY) * (toY - fromY)));
            if (length > 0)
            {
                yield return ((fromY - toY) / length, (toX - fromX) / length);
            }
        }
    }

    private (double From, double To) ReachAlong(double x, double y)
    {
        (double from, double to) = (double.PositiveInfinity, double.NegativeInfinity);
        foreach ((double cornerX, double cornerY) in corners)
        {
            double along = (cornerX * x) + (cornerY * y);
            (from, to) = (Math.Min(from, along), Math.Max(to, along));
        }

        return (from, to);
    }
}
