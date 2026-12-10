namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Track(BuildableId Id, IReadOnlyList<CurvePoint> Curve)
{
    private const int StepsPerBend = 32;

    public double LengthMetres { get; } = LengthOf(Curve);

    internal IReadOnlyList<PointInMetres> Polyline()
    {
        List<PointInMetres> points = Curve.Count > 0 ? [Curve[0].Location] : [];
        for (int i = 0; i + 1 < Curve.Count; i++)
        {
            for (int step = 1; step <= StepsPerBend; step++)
            {
                points.Add(Along(Curve[i], Curve[i + 1], (double)step / StepsPerBend));
            }
        }

        return points;
    }

    private static double LengthOf(IReadOnlyList<CurvePoint> curve)
    {
        double length = 0;
        for (int i = 0; i + 1 < curve.Count; i++)
        {
            PointInMetres previous = curve[i].Location;
            for (int step = 1; step <= StepsPerBend; step++)
            {
                PointInMetres next = Along(curve[i], curve[i + 1], (double)step / StepsPerBend);
                length += Math.Sqrt(Math.Pow(next.X - previous.X, 2) + Math.Pow(next.Y - previous.Y, 2) + Math.Pow(next.Z - previous.Z, 2));
                previous = next;
            }
        }

        return length;
    }

    private static PointInMetres Along(CurvePoint from, CurvePoint to, double t)
    {
        double h00 = (2 * t * t * t) - (3 * t * t) + 1;
        double h10 = (t * t * t) - (2 * t * t) + t;
        double h01 = (-2 * t * t * t) + (3 * t * t);
        double h11 = (t * t * t) - (t * t);
        PointInMetres p0 = from.Location;
        PointInMetres m0 = from.LeaveTangent;
        PointInMetres p1 = to.Location;
        PointInMetres m1 = to.ArriveTangent;
        return new PointInMetres(
            (h00 * p0.X) + (h10 * m0.X) + (h01 * p1.X) + (h11 * m1.X),
            (h00 * p0.Y) + (h10 * m0.Y) + (h01 * p1.Y) + (h11 * m1.Y),
            (h00 * p0.Z) + (h10 * m0.Z) + (h01 * p1.Z) + (h11 * m1.Z));
    }
}
