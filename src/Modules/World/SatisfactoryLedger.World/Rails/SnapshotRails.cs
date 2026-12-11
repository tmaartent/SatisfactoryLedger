using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Rails;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Rails;

internal static class SnapshotRails
{
    private const double CentimetresPerMetre = 100;

    private const int DecimalsOfACentimetre = 2;

    private const int DecimalsOfAHeading = 3;

    private const int BlockPalette = 8;

    public static RailsResponse For(SnapshotDocument snapshot)
    {
        if (snapshot.Rails is not { } rails)
        {
            return new RailsResponse(HoldsRails: false, [], [], [], [], [], [], KindsOf(TrainRiskReport.WithoutRails));
        }

        RailLayout layout = LayoutOf(rails);
        TrainRiskReport risks = rails.Trains is null ? TrainRiskReport.WithoutTrains : TrainRisks.Find(layout);
        Dictionary<BuildableId, int> networkOf = layout.Networks
            .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, number)))
            .ToDictionary(entry => entry.Id, entry => entry.number);
        IReadOnlyDictionary<Block, int> colourOf = layout.BlockColours(BlockPalette);
        Dictionary<Block, int> numberOf = layout.Blocks
            .Select((block, number) => (block, number))
            .ToDictionary(entry => entry.block, entry => entry.number);

        return new RailsResponse(
            HoldsRails: true,
            [
                .. layout.Tracks.Select(track => new TrackResponse(
                    track.Id.Id,
                    networkOf[track.Id],
                    numberOf[layout.BlockOf(track)],
                    colourOf[layout.BlockOf(track)],
                    layout.BlockOf(track).IsPathBlock,
                    Math.Round(track.LengthMetres, DecimalsOfACentimetre),
                    [.. track.Curve.Select(point => new TrackCurvePoint(Answered(point.Location), Answered(point.ArriveTangent), Answered(point.LeaveTangent)))])),
            ],
            [
                .. layout.Signals
                    .Select(signal => (Signal: signal, Facing: layout.FacingOf(signal)))
                    .Where(signal => signal.Facing is not null)
                    .Select(signal => new SignalResponse(
                        signal.Signal.Id.Id,
                        signal.Signal.Kind,
                        signal.Signal.IsTwoWay,
                        Answered(signal.Facing!.At),
                        Answered(signal.Facing.Towards, DecimalsOfAHeading))),
            ],
            [
                .. layout.Networks.SelectMany(network => network.Stations).Select(station => new StationResponse(
                    station.Id.Id,
                    station.Name,
                    Answered(layout.PlaceOf(new TrackEnd(station.Track, 0)).At),
                    Answered(layout.PlaceOf(new TrackEnd(station.Track, 1)).At),
                    [
                        .. station.Platforms.Select(platform => new PlatformResponse(
                            platform.Id.Id,
                            platform.Kind,
                            Answered(layout.PlaceOf(new TrackEnd(platform.Track, 0)).At),
                            Answered(layout.PlaceOf(new TrackEnd(platform.Track, 1)).At),
                            station.IsTurnedRound(platform))),
                    ])),
            ],
            [
                .. layout.BufferStops
                    .Select(stop => (stop.Id, Place: layout.PlaceOf(stop.End)))
                    .Select(stop => new BufferStopResponse(stop.Id.Id, Answered(stop.Place.At), Answered(stop.Place.Outward, DecimalsOfAHeading))),
            ],
            [.. layout.Switches.Select(junction => new SwitchResponse(Answered(layout.PlaceOf(junction.End).At), junction.Branches.Count))],
            [
                .. layout.Trains
                    .Select(train => (Train: train, Route: layout.RouteOf(train), Risks: risks.Of(train).ToList()))
                    .Select(train => new TrainResponse(
                        train.Train.Id.Id,
                        train.Train.Name,
                        train.Train.LengthMetres,
                        train.Train.IsTwoHeaded,
                        [.. train.Train.Vehicles.Select(VehicleOf)],
                        [.. layout.TimetableOf(train.Train).Select(station => new TimetableStopResponse(station is null ? null : StopAt(station)))],
                        [
                            .. train.Route.Legs.Select(leg => new LegResponse(
                                StopAt(leg.From),
                                StopAt(leg.To),
                                [.. leg.Tracks.Select(track => track.Id.Id)],
                                [.. leg.Blocks.Select(block => numberOf[block])])),
                        ],
                        [
                            .. train.Route.Unpredictable.Select(leg => new UnpredictableLegResponse(
                                leg.From is null ? null : StopAt(leg.From),
                                leg.To is null ? null : StopAt(leg.To),
                                leg.Why)),
                        ],
                        [.. train.Risks.Select(RiskOf)],
                        train.Risks.Count,
                        [.. PathSignalRoom.Of(layout, train.Train, train.Route).Select(StandingOf)],
                        [.. PassingLaneRoom.Of(layout, train.Train, train.Route).Select(StandingOf)])),
            ],
            KindsOf(risks));
    }

    private static TrainRiskResponse RiskOf(TrainRisk risk) => new(
        risk.Kind,
        [.. risk.Trains.Select(train => train.Id)],
        risk.From is null ? null : StopAt(risk.From),
        risk.To is null ? null : StopAt(risk.To),
        risk.Site,
        risk.SitsAt.Id,
        [.. risk.Tracks.Select(track => track.Id)],
        SnapshotRailDesignRisks.PositionOf(risk.Place),
        [.. risk.Numbers.Select(SnapshotDesignRisks.NumberOf)],
        [.. risk.HeldUp.Select(train => train.Id)]);

    private static TrainStandingResponse StandingOf(TrainStanding standing) => new(
        standing.Signal.Id.Id,
        Math.Round(standing.RoomMetres, DecimalsOfACentimetre),
        [.. standing.Stands.Select(SpanOf)],
        [.. standing.Tail.Select(SpanOf)],
        [.. standing.Vehicles.Select(VehicleOf)]);

    private static VehicleResponse VehicleOf(Vehicle vehicle) => new(vehicle.Id.Id, vehicle.Kind, vehicle.FacesBackwards);

    private static TrackSpanResponse SpanOf(TrackSpan span) => new(
        span.Track.Id,
        Math.Round(span.FromMetres, DecimalsOfACentimetre),
        Math.Round(span.ToMetres, DecimalsOfACentimetre));

    private static List<TrainRiskKindResponse> KindsOf(TrainRiskReport report) =>
    [
        .. TrainRiskKinds.InOrder.Select(kind =>
        {
            TrainRiskKindRow row = TrainRiskKinds.Of(kind);
            string? notCheckedBecause = report.NotChecked.GetValueOrDefault(kind);
            return new TrainRiskKindResponse(kind, row.Title, row.Summary, row.Source, row.SourceUrl.AbsoluteUri, row.Order, notCheckedBecause is null, notCheckedBecause);
        }),
    ];

    private static StopResponse StopAt(TrainStation station) => new(station.Id.Id, station.Name);

    internal static RailLayout LayoutOf(RailsDocument rails) => new(
        [
            .. rails.Tracks.Select(track => new Track(
                BuildableId.Of(track.Id),
                [.. track.Curve.Select(point => new CurvePoint(Metres(point.Location), Metres(point.ArriveTangent), Metres(point.LeaveTangent)))])),
        ],
        [.. rails.Joins.Select(join => new TrackJoin(EndOf(join.A), EndOf(join.B)))],
        [
            .. (rails.Signals ?? []).Select(signal => new Signal(
                BuildableId.Of(signal.Id),
                signal.Kind,
                [.. signal.Guarded.Select(EndOf)],
                [.. signal.Observed.Select(EndOf)],
                signal.TwoWay)
            {
                StandsAt = signal.At is { } at ? Metres(at) : null,
            }),
        ],
        [
            .. (rails.Stations ?? []).Select(station => new TrainStation(
                BuildableId.Of(station.Id),
                station.Name,
                BuildableId.Of(station.Track),
                Direction(station.Facing),
                [.. station.Platforms.Select(platform => new Platform(BuildableId.Of(platform.Id), platform.Kind, BuildableId.Of(platform.Track), Direction(platform.Facing)))])
            {
                Identifier = station.Identifier is { } identifier ? BuildableId.Of(identifier) : null,
            }),
        ],
        [.. (rails.BufferStops ?? []).Select(stop => new BufferStop(BuildableId.Of(stop.Id), EndOf(stop.End)))],
        [
            .. (rails.Trains ?? []).Select(train => new Train(
                BuildableId.Of(train.Id),
                train.Name,
                [.. train.Vehicles.Select(vehicle => new Vehicle(BuildableId.Of(vehicle.Id), vehicle.Kind, vehicle.FacesBackwards))],
                [.. train.Timetable.Select(BuildableId.Of)])),
        ]);

    private static PointInMetres Direction(PositionDocument direction) => new(direction.X, direction.Y, direction.Z);

    private static TrackEnd EndOf(TrackEndDocument end) => new(BuildableId.Of(end.Track), end.Index);

    private static PointInMetres Metres(PositionDocument position) =>
        new(position.X / CentimetresPerMetre, position.Y / CentimetresPerMetre, position.Z / CentimetresPerMetre);

    private static TrackPosition Answered(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
