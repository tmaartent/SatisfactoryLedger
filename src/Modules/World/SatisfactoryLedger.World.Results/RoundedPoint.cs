using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Results;

public static class RoundedPoint
{
    private const int DecimalsOfACentimetre = 2;

    public static PointResult Of(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
