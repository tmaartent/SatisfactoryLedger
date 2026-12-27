using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;

namespace SatisfactoryLedger.World.Map;

internal static class MapPositions
{
    private const int DecimalsOfAHeading = 3;

    public static TrackPosition Of(PointInMetres point) => RailsResultToResponse.PositionOf(RoundedPoint.Of(point));

    public static TrackPosition HeadingOf(PointInMetres point) => RailsResultToResponse.PositionOf(RoundedPoint.Of(point, DecimalsOfAHeading));

    public static TrackCurvePoint Of(CurvePoint point) => new(Of(point.Location), Of(point.ArriveTangent), Of(point.LeaveTangent));
}
