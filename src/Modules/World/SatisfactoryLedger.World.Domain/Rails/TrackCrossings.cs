namespace SatisfactoryLedger.World.Domain.Rails;

internal static class TrackCrossings
{
    private const double AtGradeWithinMetres = 2;

    private const double ClearOfTrackEndsMetres = 0.5;

    public static bool Cross(IReadOnlyList<PointInMetres> line, IReadOnlyList<PointInMetres> otherLine)
    {
        if (!BoxesMeet(line, otherLine))
        {
            return false;
        }

        List<PointInMetres> allEnds = [line[0], line[^1], otherLine[0], otherLine[^1]];
        for (int i = 0; i + 1 < line.Count; i++)
        {
            for (int j = 0; j + 1 < otherLine.Count; j++)
            {
                if (Crossing(line[i], line[i + 1], otherLine[j], otherLine[j + 1]) is { } at
                    && allEnds.All(end => end.DistanceOnTheMapTo(at) > ClearOfTrackEndsMetres))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool BoxesMeet(IReadOnlyList<PointInMetres> a, IReadOnlyList<PointInMetres> b) =>
        a.Min(point => point.X) <= b.Max(point => point.X) && b.Min(point => point.X) <= a.Max(point => point.X)
        && a.Min(point => point.Y) <= b.Max(point => point.Y) && b.Min(point => point.Y) <= a.Max(point => point.Y);

    private static PointInMetres? Crossing(PointInMetres a, PointInMetres b, PointInMetres c, PointInMetres d)
    {
        double denominator = ((b.X - a.X) * (d.Y - c.Y)) - ((b.Y - a.Y) * (d.X - c.X));
        if (denominator == 0)
        {
            return null;
        }

        double t = (((c.X - a.X) * (d.Y - c.Y)) - ((c.Y - a.Y) * (d.X - c.X))) / denominator;
        double u = (((c.X - a.X) * (b.Y - a.Y)) - ((c.Y - a.Y) * (b.X - a.X))) / denominator;
        if (t is < 0 or > 1 || u is < 0 or > 1)
        {
            return null;
        }

        double z = a.Z + (t * (b.Z - a.Z));
        double otherZ = c.Z + (u * (d.Z - c.Z));
        return Math.Abs(z - otherZ) <= AtGradeWithinMetres ? new PointInMetres(a.X + (t * (b.X - a.X)), a.Y + (t * (b.Y - a.Y)), z) : null;
    }
}
