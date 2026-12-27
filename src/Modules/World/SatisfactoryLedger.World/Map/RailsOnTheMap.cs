using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Rails;
using SatisfactoryLedger.World.Results;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Map;

internal static class RailsOnTheMap
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfAYaw = 2;

    extension(MapRails)
    {
        public static MapRails From(Wire.RailLayoutDocument? rails) =>
            rails is null ? new MapRails([], [], [], []) : From(DocumentToLayout.LayoutOf(rails));
    }

    private static MapRails From(RailLayout layout)
    {
        Dictionary<BuildableId, (int Number, bool Unused)> networkOf = layout.Networks
            .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, Network: (number, layout.IsUnused(network)))))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        return new MapRails(
            [
                .. layout.Tracks.Select(track => new MapTrack(
                    track.Id.Id,
                    networkOf[track.Id].Number,
                    networkOf[track.Id].Unused,
                    Math.Round(track.LengthMetres, DecimalsOfACentimetre),
                    [.. track.Curve.Select(MapPositions.Of)])),
            ],
            [
                .. layout.Signals
                    .Select(signal => (Signal: signal, Facing: layout.FacingOf(signal)))
                    .Where(signal => signal.Facing is not null)
                    .Select(signal => new SignalResponse(
                        signal.Signal.Id.Id,
                        signal.Signal.Kind.As<SignalKind>(),
                        signal.Signal.IsTwoWay,
                        MapPositions.Of(signal.Facing!.At),
                        MapPositions.HeadingOf(signal.Facing.Towards))),
            ],
            [
                .. layout.BufferStops
                    .Select(stop => (stop.Id, stop.End.Track, Place: layout.PlaceOf(stop.End)))
                    .Select(stop => new BufferStopResponse(stop.Id.Id, stop.Track.Id, MapPositions.Of(stop.Place.At), MapPositions.HeadingOf(stop.Place.Outward))),
            ],
            [
                .. layout.Networks.SelectMany(network => network.Stations)
                    .Select(station => (Station: station, Ends: EndsOf(layout, station.Track)))
                    .Select(station => new StationResponse(
                        station.Station.Id.Id,
                        station.Station.Name,
                        station.Ends.From,
                        station.Ends.To,
                        [
                            .. station.Station.Platforms
                                .Select(platform => (Platform: platform, Ends: EndsOf(layout, platform.Track)))
                                .Select(platform => new PlatformResponse(
                                    platform.Platform.Id.Id,
                                    platform.Platform.Kind.As<PlatformKind>(),
                                    platform.Ends.From,
                                    platform.Ends.To,
                                    station.Station.IsTurnedRound(platform.Platform),
                                    BuildingOf(platform.Platform.ClassName, layout.PlaceOf(platform.Platform), platform.Platform.Facing))),
                        ],
                        BuildingOf(station.Station.ClassName, layout.PlaceOf(station.Station), station.Station.Facing))),
            ]);
    }

    private static RailBuildingResponse? BuildingOf(string? className, PointInMetres place, PointInMetres facing) =>
        className is null
            ? null
            : new RailBuildingResponse(className, MapPositions.Of(place), Math.Round(Math.Atan2(facing.Y, facing.X) * 180 / Math.PI, DecimalsOfAYaw));

    private static (TrackPosition From, TrackPosition To) EndsOf(RailLayout layout, BuildableId track) =>
        (MapPositions.Of(layout.PlaceOf(new TrackEnd(track, 0)).At), MapPositions.Of(layout.PlaceOf(new TrackEnd(track, 1)).At));
}
