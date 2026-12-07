using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record PositionDocument(double X, double Y, double Z)
{
    public static PositionDocument From(SavedPosition position) => new(position.X, position.Y, position.Z);
}