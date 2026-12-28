using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record TrackPosition(double X, double Y, double Z)
{
    public static TrackPosition From(PointResult point) => new(point.X, point.Y, point.Z);
}
