using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskPosition(double X, double Y, double Z)
{
    public static DesignRiskPosition? From(PointResult? place) => place is { } at ? new(at.X, at.Y, at.Z) : null;
}
