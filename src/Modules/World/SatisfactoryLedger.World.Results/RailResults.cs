using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;

using RailDesignRiskKind = SatisfactoryLedger.World.Domain.Rails.RailDesignRiskKind;
using RailDesignRiskOrder = SatisfactoryLedger.World.Domain.Rails.RailDesignRiskOrder;
using TrainRiskKind = SatisfactoryLedger.World.Domain.Rails.TrainRiskKind;
using TrainRiskOrder = SatisfactoryLedger.World.Domain.Rails.TrainRiskOrder;
using Wire = SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public static class RailResults
{
    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfAHeading = 3;

    private const int BlockPalette = 8;

    extension(RailsResult)
    {
        public static RailsResult Compute(Wire.RailsDocument rails)
        {
            ArgumentNullException.ThrowIfNull(rails);
            if (rails.Layout is not { } document)
            {
                return new RailsResult(
                    RailsResult.CurrentVersion,
                    HoldsRails: false,
                    [],
                    [],
                    [],
                    [],
                    [],
                    [],
                    ReportDocumentOf(TrainRiskKinds.Ranking.NotChecked<TrainRisk>(RailDesignRiskKinds.NotCheckedWithoutRails)),
                    ReportDocumentOf(RailDesignRiskKinds.Ranking.NotChecked<RailDesignRisk>(RailDesignRiskKinds.NotCheckedWithoutRails)));
            }

            RailLayout layout = DocumentToLayout.LayoutOf(document);
            RailRiskReport<TrainRiskKind, TrainRisk> risks = document.Trains is null
                ? TrainRiskKinds.Ranking.NotChecked<TrainRisk>(TrainRiskKinds.NotCheckedWithoutTrains)
                : TrainRisks.Find(layout);
            RailRiskReport<RailDesignRiskKind, RailDesignRisk> designRisks = RailDesignRisks.Find(layout);
            ILookup<BuildableId, int> risksOf = risks.Risks
                .SelectMany((risk, index) => risk.Trains.Select(train => (Train: train, Index: index)))
                .ToLookup(entry => entry.Train, entry => entry.Index);
            Dictionary<BuildableId, int> networkOf = layout.Networks
                .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, number)))
                .ToDictionary(entry => entry.Id, entry => entry.number);
            IReadOnlyDictionary<Block, int> colourOf = layout.BlockColours(BlockPalette);
            Dictionary<Block, int> numberOf = layout.Blocks
                .Select((block, number) => (block, number))
                .ToDictionary(entry => entry.block, entry => entry.number);

            return new RailsResult(
                RailsResult.CurrentVersion,
                HoldsRails: true,
                [
                    .. layout.Tracks.Select(track => new TrackResult(
                        track.Id.Id,
                        networkOf[track.Id],
                        numberOf[layout.BlockOf(track)],
                        colourOf[layout.BlockOf(track)],
                        layout.BlockOf(track).IsPathBlock,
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
                ],
                [.. layout.Switches.Select(junction => new SwitchResult(Answered(layout.PlaceOf(junction.End).At), junction.Branches.Count))],
                [
                    .. layout.Trains
                        .Select(train => (Train: train, Route: layout.RouteOf(train)))
                        .Select(train => new TrainResult(
                            train.Train.Id.Id,
                            train.Train.Name,
                            train.Train.LengthMetres,
                            train.Train.IsTwoHeaded,
                            [.. train.Train.Vehicles.Select(VehicleOf)],
                            [.. layout.TimetableOf(train.Train).Select(station => station is null ? null : StopAt(station))],
                            [
                                .. train.Route.Legs.Select(leg => new LegResult(
                                    StopAt(leg.From),
                                    StopAt(leg.To),
                                    [.. leg.Tracks.Select(track => track.Id.Id)],
                                    [.. leg.Blocks.Select(block => numberOf[block])])),
                            ],
                            [
                                .. train.Route.Unpredictable.Select(leg => new UnpredictableLegResult(
                                    leg.From is null ? null : StopAt(leg.From),
                                    leg.To is null ? null : StopAt(leg.To),
                                    leg.Why.As<Wire.LegProblem>())),
                            ],
                            [.. risksOf[train.Train.Id]],
                            risksOf[train.Train.Id].Count())),
                ],
                ReportDocumentOf(risks),
                ReportDocumentOf(designRisks));
        }
    }

    private static TrainRiskResult RiskOf(TrainRisk risk) => new(
        risk.Kind.As<Wire.TrainRiskKind>(),
        [.. risk.Trains.Select(train => train.Id)],
        risk.From is null ? null : StopAt(risk.From),
        risk.To is null ? null : StopAt(risk.To),
        risk.Site.As<Wire.TrainRiskSite>(),
        risk.SitsAt.Id,
        [.. risk.Tracks.Select(track => track.Id)],
        PositionOf(risk.Place),
        [.. risk.Numbers.Select(PipeResults.NumberOf)],
        [.. risk.HeldUp.Select(train => train.Id)],
        risk.Standing is null ? null : StandingOf(risk.Standing));

    private static RailDesignRiskResult RiskOf(RailDesignRisk risk) => new(
        risk.Kind.As<Wire.RailDesignRiskKind>(),
        risk.Site.As<Wire.RailRiskSite>(),
        risk.SitsAt.Id,
        [.. risk.Tracks.Select(track => track.Id)],
        [.. risk.SignalsInError.Select(signal => signal.Id)],
        PositionOf(risk.Place),
        [.. risk.Numbers.Select(PipeResults.NumberOf)],
        risk.Unused,
        risk.Trains,
        [.. risk.Signals.Select(signal => signal.Id)]);

    private static RailRiskReportResult<Wire.TrainRiskKind, Wire.TrainRiskOrder, TrainRiskResult> ReportDocumentOf(RailRiskReport<TrainRiskKind, TrainRisk> report) =>
        ReportDocumentOf<TrainRiskKind, TrainRiskOrder, TrainRisk, Wire.TrainRiskKind, Wire.TrainRiskOrder, TrainRiskResult>(report, TrainRiskKinds.Of, RiskOf);

    private static RailRiskReportResult<Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder, RailDesignRiskResult> ReportDocumentOf(RailRiskReport<RailDesignRiskKind, RailDesignRisk> report) =>
        ReportDocumentOf<RailDesignRiskKind, RailDesignRiskOrder, RailDesignRisk, Wire.RailDesignRiskKind, Wire.RailDesignRiskOrder, RailDesignRiskResult>(report, RailDesignRiskKinds.Of, RiskOf);

    private static RailRiskReportResult<TWireKind, TWireOrder, TStored> ReportDocumentOf<TKind, TOrder, TRisk, TWireKind, TWireOrder, TStored>(
        RailRiskReport<TKind, TRisk> report, Func<TKind, RailRiskKindRow<TOrder>> rowOf, Func<TRisk, TStored> riskOf)
        where TKind : struct, Enum
        where TOrder : struct, Enum
        where TRisk : IRailRisk<TKind>
        where TWireKind : struct, Enum
        where TWireOrder : struct, Enum =>
        new(
            report.NotCheckedBecause,
            [
                .. report.Kinds.Select(kind => (kind.Kind, kind.Count, Row: rowOf(kind.Kind))).Select(kind => new RailRiskKindDocument<TWireKind, TWireOrder>(
                    kind.Kind.As<TWireKind>(),
                    kind.Row.Title,
                    kind.Row.Summary,
                    kind.Row.Source,
                    kind.Row.SourceUrl.AbsoluteUri,
                    kind.Row.Order.As<TWireOrder>(),
                    kind.Count)),
            ],
            [.. report.Risks.Select(riskOf)]);

    private static TrainStandingResult StandingOf(TrainStanding standing) => new(
        standing.Signal.Id.Id,
        Math.Round(standing.RoomMetres, DecimalsOfACentimetre),
        [.. standing.Stands.Select(SpanOf)],
        [.. standing.Tail.Select(SpanOf)],
        [.. standing.Vehicles.Select(VehicleOf)]);

    private static VehicleDocument VehicleOf(Vehicle vehicle) => new(vehicle.Id.Id, vehicle.Kind.As<Wire.VehicleKind>(), vehicle.FacesBackwards);

    private static TrackSpanResult SpanOf(TrackSpan span) => new(
        span.Track.Id,
        Math.Round(span.FromMetres, DecimalsOfACentimetre),
        Math.Round(span.ToMetres, DecimalsOfACentimetre));

    private static StopResult StopAt(TrainStation station) => new(station.Id.Id, station.Name);

    private static PointResult? PositionOf(PointInMetres? place) => place is { } at ? Answered(at) : null;

    private static PointResult Answered(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
