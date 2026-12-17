using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Map;

internal static class RailShapesToMap
{
    extension(MapRails)
    {
        public static MapRails From(RailShapes shapes) => new(
            [
                .. shapes.Tracks.Select(track => new MapTrack(
                    track.Id,
                    track.RailNetwork,
                    track.Unused,
                    track.LengthMetres,
                    [.. track.Curve.Select(point => new TrackCurvePoint(PositionOf(point.Location), PositionOf(point.ArriveTangent), PositionOf(point.LeaveTangent)))])),
            ],
            [.. shapes.Signals.Select(signal => new SignalResponse(signal.Id, signal.Kind.As<SignalKind>(), signal.TwoWay, PositionOf(signal.At), PositionOf(signal.Towards)))],
            [.. shapes.BufferStops.Select(stop => new BufferStopResponse(stop.Id, PositionOf(stop.At), PositionOf(stop.Towards)))],
            [
                .. shapes.Stations.Select(station => new StationResponse(
                    station.Id,
                    station.Name,
                    PositionOf(station.From),
                    PositionOf(station.To),
                    [
                        .. station.Platforms.Select(platform => new PlatformResponse(
                            platform.Id,
                            platform.Kind.As<PlatformKind>(),
                            PositionOf(platform.From),
                            PositionOf(platform.To),
                            platform.TurnedRound)),
                    ])),
            ]);
    }

    private static TrackPosition PositionOf(Wire.PointResult point) => new(point.X, point.Y, point.Z);
}
