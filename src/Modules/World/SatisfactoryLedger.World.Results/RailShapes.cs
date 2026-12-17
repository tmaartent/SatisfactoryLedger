using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record RailShapes(
    IReadOnlyList<TrackShape> Tracks,
    IReadOnlyList<SignalResult> Signals,
    IReadOnlyList<StationResult> Stations,
    IReadOnlyList<BufferStopResult> BufferStops)
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfAHeading = 3;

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
                    [.. track.Curve.Select(point => new CurvePointResult(Answered(point.Location), Answered(point.ArriveTangent), Answered(point.LeaveTangent)))])),
            ],
            [
                .. layout.Signals
                    .Select(signal => (Signal: signal, Facing: layout.FacingOf(signal)))
                    .Where(signal => signal.Facing is not null)
                    .Select(signal => new SignalResult(
                        signal.Signal.Id.Id,
                        signal.Signal.Kind.As<Wire.SignalKind>(),
                        signal.Signal.IsTwoWay,
                        Answered(signal.Facing!.At),
                        Answered(signal.Facing.Towards, DecimalsOfAHeading))),
            ],
            [
                .. layout.Networks.SelectMany(network => network.Stations).Select(station => new StationResult(
                    station.Id.Id,
                    station.Name,
                    Answered(layout.PlaceOf(new TrackEnd(station.Track, 0)).At),
                    Answered(layout.PlaceOf(new TrackEnd(station.Track, 1)).At),
                    [
                        .. station.Platforms.Select(platform => new PlatformResult(
                            platform.Id.Id,
                            platform.Kind.As<Wire.PlatformKind>(),
                            Answered(layout.PlaceOf(new TrackEnd(platform.Track, 0)).At),
                            Answered(layout.PlaceOf(new TrackEnd(platform.Track, 1)).At),
                            station.IsTurnedRound(platform))),
                    ])),
            ],
            [
                .. layout.BufferStops
                    .Select(stop => (stop.Id, Place: layout.PlaceOf(stop.End)))
                    .Select(stop => new BufferStopResult(stop.Id.Id, Answered(stop.Place.At), Answered(stop.Place.Outward, DecimalsOfAHeading))),
            ]);
    }

    internal static PointResult Answered(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
