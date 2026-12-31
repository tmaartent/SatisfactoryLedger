namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class GroundCovered
{
    private readonly (double X, double Y)[] corners;

    private (double X, double Y)[]? acrossItsSides;

    public GroundCovered(IReadOnlyList<(double X, double Y)> corners)
    {
        this.corners = corners as (double X, double Y)[] ?? [.. corners];
        (West, East) = ReachAlong(1, 0);
        (North, South) = ReachAlong(0, 1);
    }

    public double West { get; }

    public double East { get; }

    public double North { get; }

    public double South { get; }

    public bool SharesMoreThan(double centimetres, GroundCovered other) =>
        Math.Min(East, other.East) - Math.Max(West, other.West) > centimetres
        && Math.Min(South, other.South) - Math.Max(North, other.North) > centimetres
        && !IsApartAlongASideOf(this, other, centimetres)
        && !IsApartAlongASideOf(other, this, centimetres);

    private static bool IsApartAlongASideOf(GroundCovered one, GroundCovered other, double centimetres)
    {
        foreach ((double x, double y) in one.AcrossItsSides)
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

    public bool Covers(double x, double y)
    {
        (bool left, bool right) = (false, false);
        for (int side = 0; side < corners.Length; side++)
        {
            (double fromX, double fromY) = corners[side];
            (double toX, double toY) = corners[(side + 1) % corners.Length];
            double turn = ((toX - fromX) * (y - fromY)) - ((toY - fromY) * (x - fromX));
            left |= turn < 0;
            right |= turn > 0;
        }

        return !(left && right);
    }

    public (double X, double Y)[] AcrossItsSides => acrossItsSides ??= DirectionsAcrossItsSides();

    private (double X, double Y)[] DirectionsAcrossItsSides()
    {
        List<(double X, double Y)> across = new(corners.Length);
        for (int side = 0; side < corners.Length; side++)
        {
            (double fromX, double fromY) = corners[side];
            (double toX, double toY) = corners[(side + 1) % corners.Length];
            double length = Math.Sqrt(((toX - fromX) * (toX - fromX)) + ((toY - fromY) * (toY - fromY)));
            if (length > 0)
            {
                across.Add(((fromY - toY) / length, (toX - fromX) / length));
            }
        }

        return [.. across];
    }

    public (double From, double To) ReachAlong(double x, double y)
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
