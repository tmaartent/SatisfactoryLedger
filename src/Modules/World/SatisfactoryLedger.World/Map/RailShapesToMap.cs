using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;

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
                    [.. track.Curve.Select(point => new TrackCurvePoint(RailsResultToResponse.PositionOf(point.Location), RailsResultToResponse.PositionOf(point.ArriveTangent), RailsResultToResponse.PositionOf(point.LeaveTangent)))])),
            ],
            [.. shapes.Signals.Select(signal => new SignalResponse(signal.Id, signal.Kind.As<SignalKind>(), signal.TwoWay, RailsResultToResponse.PositionOf(signal.At), RailsResultToResponse.PositionOf(signal.Towards)))],
            [.. shapes.BufferStops.Select(stop => new BufferStopResponse(stop.Id, stop.Track, RailsResultToResponse.PositionOf(stop.At), RailsResultToResponse.PositionOf(stop.Towards)))],
            [
                .. shapes.Stations.Select(station => new StationResponse(
                    station.Id,
                    station.Name,
                    RailsResultToResponse.PositionOf(station.From),
                    RailsResultToResponse.PositionOf(station.To),
                    [
                        .. station.Platforms.Select(platform => new PlatformResponse(
                            platform.Id,
                            platform.Kind.As<PlatformKind>(),
                            RailsResultToResponse.PositionOf(platform.From),
                            RailsResultToResponse.PositionOf(platform.To),
                            platform.TurnedRound,
                            BuildingOf(platform.Building))),
                    ],
                    BuildingOf(station.Building))),
            ]);
    }

    private const double CentimetresPerMetre = 100;

    private static RailBuildingResponse? BuildingOf(Wire.RailBuildingResult? building) => building is null
        ? null
        : new RailBuildingResponse(
            building.ClassName,
            new PositionDocument(building.At.X * CentimetresPerMetre, building.At.Y * CentimetresPerMetre, building.At.Z * CentimetresPerMetre),
            building.Yaw);
}
