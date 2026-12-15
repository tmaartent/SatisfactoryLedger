using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Results;

using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Rails;

internal static class RailsResultToResponse
{
    extension(RailsResponse)
    {
        public static RailsResponse From(Wire.RailsResult rails)
        {
            ArgumentNullException.ThrowIfNull(rails);
            return new RailsResponse(
                rails.HoldsRails,
                [
                    .. rails.Tracks.Select(track => new TrackResponse(
                        track.Id,
                        track.RailNetwork,
                        track.Block,
                        track.BlockColour,
                        track.PathBlock,
                        track.LengthMetres,
                        [.. track.Curve.Select(point => new TrackCurvePoint(PositionOf(point.Location), PositionOf(point.ArriveTangent), PositionOf(point.LeaveTangent)))])),
                ],
                [.. rails.Signals.Select(signal => new SignalResponse(signal.Id, signal.Kind.As<SignalKind>(), signal.TwoWay, PositionOf(signal.At), PositionOf(signal.Towards)))],
                [
                    .. rails.Stations.Select(station => new StationResponse(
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
                ],
                [.. rails.BufferStops.Select(stop => new BufferStopResponse(stop.Id, PositionOf(stop.At), PositionOf(stop.Towards)))],
                [.. rails.Switches.Select(junction => new SwitchResponse(PositionOf(junction.At), junction.Tracks))],
                [
                    .. rails.Trains.Select(train => new TrainResponse(
                        train.Id,
                        train.Name,
                        train.Length,
                        train.TwoHeaded,
                        [.. train.Vehicles.Select(VehicleOf)],
                        [.. train.Stops.Select(stop => new TimetableStopResponse(stop is null ? null : StopOf(stop)))],
                        [.. train.Legs.Select(leg => new LegResponse(StopOf(leg.From), StopOf(leg.To), leg.Tracks, leg.Blocks))],
                        [
                            .. train.UnpredictableLegs.Select(leg => new UnpredictableLegResponse(
                                leg.From is null ? null : StopOf(leg.From),
                                leg.To is null ? null : StopOf(leg.To),
                                leg.Why.As<LegProblem>())),
                        ],
                        [.. train.Risks.Select(RiskOf)],
                        train.Risks.Count,
                        [.. train.AfterPathBlocks.Select(StandingOf)],
                        [.. train.InPassingLanes.Select(StandingOf)])),
                ],
                [
                    .. TrainRiskKinds.InOrder.Select(kind =>
                    {
                        TrainRiskKindRow row = TrainRiskKinds.Of(kind);
                        string? notCheckedBecause = rails.TrainRisksNotChecked.FirstOrDefault(entry => entry.Kind.As<TrainRiskKind>() == kind)?.Because;
                        return new TrainRiskKindResponse(kind, row.Title, row.Summary, row.Source, row.SourceUrl.AbsoluteUri, row.Order, notCheckedBecause is null, notCheckedBecause);
                    }),
                ]);
        }
    }

    private static TrainRiskResponse RiskOf(Wire.TrainRiskResult risk) => new(
        risk.Kind.As<TrainRiskKind>(),
        risk.Trains,
        risk.From is null ? null : StopOf(risk.From),
        risk.To is null ? null : StopOf(risk.To),
        risk.Site.As<TrainRiskSite>(),
        risk.SitsAt,
        risk.Tracks,
        DesignRiskPositionOf(risk.Position),
        [.. risk.Numbers.Select(NumberOf)],
        risk.HeldUp);

    private static TrainStandingResponse StandingOf(Wire.TrainStandingResult standing) => new(
        standing.Signal,
        standing.Room,
        [.. standing.Stands.Select(SpanOf)],
        [.. standing.Tail.Select(SpanOf)],
        [.. standing.Vehicles.Select(VehicleOf)]);

    private static TrackSpanResponse SpanOf(Wire.TrackSpanResult span) => new(span.Track, span.From, span.To);

    private static VehicleResponse VehicleOf(Wire.VehicleDocument vehicle) => new(vehicle.Id, vehicle.Kind.As<VehicleKind>(), vehicle.FacesBackwards);

    private static StopResponse StopOf(Wire.StopResult stop) => new(stop.Station, stop.Name);

    internal static DesignRiskNumber NumberOf(Wire.RiskNumberResult number) => new(number.Name, number.Value, number.Unit);

    internal static DesignRiskPosition? DesignRiskPositionOf(Wire.PointResult? place) => place is { } at ? new DesignRiskPosition(at.X, at.Y, at.Z) : null;

    private static TrackPosition PositionOf(Wire.PointResult point) => new(point.X, point.Y, point.Z);
}
