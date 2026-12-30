namespace SatisfactoryLedger.World.Domain.Foundations;

internal readonly record struct LevelPlace(Corner Middle, double Cos, double Sin, double HalfX, double HalfY)
{
    public bool CanTouch(LevelPlace other)
    {
        (double x, double y) = (other.Middle.X - Middle.X, other.Middle.Y - Middle.Y);
        double furthest = HalfX + HalfY + other.HalfX + other.HalfY + (4 * Tolerance.Centimetres);
        return Math.Abs(other.Middle.Z - Middle.Z) <= Tolerance.Centimetres && (x * x) + (y * y) <= furthest * furthest;
    }

    public double SharedWith(Edge edge)
    {
        (double fromX, double fromY) = Seen(edge.From);
        (double toX, double toY) = Seen(edge.To);
        (double start, double end) = (0, 1);
        if (!Within(fromX, toX - fromX, HalfX + Tolerance.Centimetres, ref start, ref end)
            || !Within(fromY, toY - fromY, HalfY + Tolerance.Centimetres, ref start, ref end))
        {
            return NoContact;
        }

        double height = edge.From.Z + ((edge.To.Z - edge.From.Z) * (start + end) / 2);
        (double x, double y) = (toX - fromX, toY - fromY);
        return Math.Abs(height - Middle.Z) > Tolerance.Centimetres ? NoContact : (end - start) * Math.Sqrt((x * x) + (y * y));
    }

    public const double NoContact = -1;

    private (double X, double Y) Seen(Corner corner)
    {
        (double x, double y) = (corner.X - Middle.X, corner.Y - Middle.Y);
        return ((x * Cos) + (y * Sin), (y * Cos) - (x * Sin));
    }

    private static bool Within(double from, double along, double reach, ref double start, ref double end)
    {
        if (along == 0)
        {
            return Math.Abs(from) <= reach;
        }

        (double enter, double leave) = ((-reach - from) / along, (reach - from) / along);
        start = Math.Max(start, Math.Min(enter, leave));
        end = Math.Min(end, Math.Max(enter, leave));
        return start <= end;
    }
}
