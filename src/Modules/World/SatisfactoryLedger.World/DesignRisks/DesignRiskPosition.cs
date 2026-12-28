using System.Diagnostics.CodeAnalysis;

using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskPosition(double X, double Y, double Z)
{
    [return: NotNullIfNotNull(nameof(place))]
    public static DesignRiskPosition? From(PointResult? place) => place is { } at ? new(at.X, at.Y, at.Z) : null;
}
