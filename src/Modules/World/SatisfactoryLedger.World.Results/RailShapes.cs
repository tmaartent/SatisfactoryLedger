using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record RailShapes(
    IReadOnlyList<TrackShape> Tracks,
    IReadOnlyList<SignalShape> Signals,
    IReadOnlyList<StationShape> Stations,
    IReadOnlyList<BufferStopShape> BufferStops)
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfAHeading = 3;

    private const int DecimalsOfAYaw = 2;

    public static RailShapes Of(Wire.RailLayoutDocument? rails) =>
        rails is null ? new RailShapes([], [], [], []) : Of(DocumentToLayout.LayoutOf(rails));

    internal static RailShapes Of(RailLayout layout)
    {
        Dictionary<BuildableId, (int Number, bool Unused)> networkOf = layout.Networks
            .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, Network: (number, layout.IsUnused(network)))))
            .ToDictionary(entry => entry.Id, entry => entry.Network);
        return new RailShapes(
            [
                .. layout.Tracks.Select(track => new TrackShape(
                    track.Id.Id,
                    networkOf[track.Id].Number,
                    networkOf[track.Id].Unused,
                    Math.Round(track.LengthMetres, DecimalsOfACentimetre),
                    [.. track.Curve.Select(Answered)])),
            ],
            [
                .. layout.Signals
                    .Select(signal => (Signal: signal, Facing: layout.FacingOf(signal)))
                    .Where(signal => signal.Facing is not null)
                    .Select(signal => new SignalShape(
                        signal.Signal.Id.Id,
                        signal.Signal.Kind.As<Wire.SignalKind>(),
                        signal.Signal.IsTwoWay,
                        Answered(signal.Facing!.At),
                        Answered(signal.Facing.Towards, DecimalsOfAHeading))),
            ],
            [
                .. layout.Networks.SelectMany(network => network.Stations)
                    .Select(station => (Station: station, Ends: EndsOf(layout, station.Track)))
                    .Select(station => new StationShape(
                        station.Station.Id.Id,
                        station.Station.Name,
                        station.Ends.From,
                        station.Ends.To,
                        [
                            .. station.Station.Platforms
                                .Select(platform => (Platform: platform, Ends: EndsOf(layout, platform.Track)))
                                .Select(platform => new PlatformShape(
                                    platform.Platform.Id.Id,
                                    platform.Platform.Kind.As<Wire.PlatformKind>(),
                                    platform.Ends.From,
                                    platform.Ends.To,
                                    station.Station.IsTurnedRound(platform.Platform),
                                    BuildingOf(platform.Platform.ClassName, platform.Ends, platform.Platform.Facing))),
                        ],
                        BuildingOf(station.Station.ClassName, station.Ends, station.Station.Facing))),
            ],
            [
                .. layout.BufferStops
                    .Select(stop => (stop.Id, stop.End.Track, Place: layout.PlaceOf(stop.End)))
                    .Select(stop => new BufferStopShape(stop.Id.Id, stop.Track.Id, Answered(stop.Place.At), Answered(stop.Place.Outward, DecimalsOfAHeading))),
            ]);
    }

    private static RailBuildingShape? BuildingOf(string? className, (PointResult From, PointResult To) ends, PointInMetres facing) =>
        className is null
            ? null
            : new RailBuildingShape(
                className,
                new PointResult(
                    Math.Round((ends.From.X + ends.To.X) / 2, DecimalsOfACentimetre),
                    Math.Round((ends.From.Y + ends.To.Y) / 2, DecimalsOfACentimetre),
                    Math.Round((ends.From.Z + ends.To.Z) / 2, DecimalsOfACentimetre)),
                Math.Round(Math.Atan2(facing.Y, facing.X) * 180 / Math.PI, DecimalsOfAYaw));

    private static (PointResult From, PointResult To) EndsOf(RailLayout layout, BuildableId track) =>
        (Answered(layout.PlaceOf(new TrackEnd(track, 0)).At), Answered(layout.PlaceOf(new TrackEnd(track, 1)).At));

    internal static CurvePointShape Answered(CurvePoint point) =>
        new(Answered(point.Location), Answered(point.ArriveTangent), Answered(point.LeaveTangent));

    internal static PointResult Answered(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
