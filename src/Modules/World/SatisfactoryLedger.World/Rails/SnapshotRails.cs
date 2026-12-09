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
            return new RailsResponse(HoldsRails: false, [], []);
        }

        RailLayout layout = LayoutOf(rails);
        Dictionary<BuildableId, int> networkOf = layout.Networks
            .SelectMany((network, number) => network.Tracks.Select(track => (track.Id, number)))
            .ToDictionary(entry => entry.Id, entry => entry.number);
        IReadOnlyDictionary<Block, int> colourOf = layout.BlockColours(BlockPalette);
        Dictionary<BuildableId, (int Number, int Colour, bool IsPathBlock)> blockOf = layout.Networks
            .SelectMany(network => network.Blocks)
            .SelectMany((block, number) => block.Tracks.Select(track => (track.Id, Block: (number, colourOf[block], block.IsPathBlock))))
            .ToDictionary(entry => entry.Id, entry => entry.Block);

        return new RailsResponse(
            HoldsRails: true,
            [
                .. layout.Tracks.Select(track => new TrackResponse(
                    track.Id.Id,
                    networkOf[track.Id],
                    blockOf[track.Id].Number,
                    blockOf[track.Id].Colour,
                    blockOf[track.Id].IsPathBlock,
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
            ]);
    }

    private static RailLayout LayoutOf(RailsDocument rails) => new(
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
                signal.TwoWay)),
        ]);

    private static TrackEnd EndOf(TrackEndDocument end) => new(BuildableId.Of(end.Track), end.Index);

    private static PointInMetres Metres(PositionDocument position) =>
        new(position.X / CentimetresPerMetre, position.Y / CentimetresPerMetre, position.Z / CentimetresPerMetre);

    private static TrackPosition Answered(PointInMetres point, int decimals = DecimalsOfACentimetre) => new(
        Math.Round(point.X, decimals),
        Math.Round(point.Y, decimals),
        Math.Round(point.Z, decimals));
}
