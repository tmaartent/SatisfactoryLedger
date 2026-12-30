using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record CurvePointDocument(PositionDocument Location, PositionDocument ArriveTangent, PositionDocument LeaveTangent)
{
    private const int StepsPerStretch = 6;

    public static CurvePointDocument From(SavedCurvePoint point) =>
        new(Rounded(point.Location), Rounded(point.ArriveTangent), Rounded(point.LeaveTangent));

    public static IEnumerable<PositionDocument> Along(IReadOnlyList<CurvePointDocument> curve)
    {
        yield return curve[0].Location;
        for (int i = 0; i + 1 < curve.Count; i++)
        {
            (PositionDocument from, PositionDocument to) = (curve[i].Location, curve[i + 1].Location);
            (PositionDocument leave, PositionDocument arrive) = (curve[i].LeaveTangent, curve[i + 1].ArriveTangent);
            for (int step = 1; step <= StepsPerStretch; step++)
            {
                double t = (double)step / StepsPerStretch;
                (double h00, double h10, double h01, double h11) =
                    ((2 * t * t * t) - (3 * t * t) + 1, (t * t * t) - (2 * t * t) + t, (-2 * t * t * t) + (3 * t * t), (t * t * t) - (t * t));
                yield return new PositionDocument(
                    (h00 * from.X) + (h10 * leave.X) + (h01 * to.X) + (h11 * arrive.X),
                    (h00 * from.Y) + (h10 * leave.Y) + (h01 * to.Y) + (h11 * arrive.Y),
                    (h00 * from.Z) + (h10 * leave.Z) + (h01 * to.Z) + (h11 * arrive.Z));
            }
        }
    }

    private static PositionDocument Rounded(SavedPosition position) =>
        new(Math.Round(position.X, 2), Math.Round(position.Y, 2), Math.Round(position.Z, 2));
}