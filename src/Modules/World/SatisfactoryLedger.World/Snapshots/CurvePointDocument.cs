using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record CurvePointDocument(PositionDocument Location, PositionDocument ArriveTangent, PositionDocument LeaveTangent)
{
    public static CurvePointDocument From(SavedCurvePoint point) =>
        new(Rounded(point.Location), Rounded(point.ArriveTangent), Rounded(point.LeaveTangent));

    private static PositionDocument Rounded(SavedPosition position) =>
        new(Math.Round(position.X, 2), Math.Round(position.Y, 2), Math.Round(position.Z, 2));
}