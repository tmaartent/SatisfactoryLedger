namespace SatisfactoryLedger.World.Domain.Pipes;

public static class HeadLift
{
    public const double OfFluidOutput = 10;

    public const double MaxOverDesign = 1.1;

    public static IReadOnlyDictionary<BuildableId, double> Reaches(
        IReadOnlyCollection<PipePiece> pieces,
        IEnumerable<(BuildableId A, BuildableId B)> links,
        IEnumerable<FluidOutput> outputs,
        HeadLiftAt at = HeadLiftAt.Design)
    {
        double scale = at == HeadLiftAt.Max ? MaxOverDesign : 1;
        Dictionary<BuildableId, PipePiece> byId = pieces.ToDictionary(piece => piece.Id);
        ILookup<BuildableId, BuildableId> touching = links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        Dictionary<BuildableId, double> reaches = [];

        Queue<(BuildableId Piece, double Reach, BuildableId? From)> flowing = new(outputs.Select(output =>
            (output.Pipe, output.PipeEndHeightMetres + (OfFluidOutput * scale), (BuildableId?)null)));
        while (flowing.TryDequeue(out (BuildableId Piece, double Reach, BuildableId? From) next))
        {
            if (!byId.TryGetValue(next.Piece, out PipePiece? piece)
                || piece.CarriesGas
                || (piece.Lift is { } back && back.Outlet == next.From)
                || (reaches.TryGetValue(next.Piece, out double reached) && reached >= next.Reach))
            {
                continue;
            }

            reaches[next.Piece] = next.Reach;
            if (piece.Lift is { } lift)
            {
                flowing.Enqueue((lift.Outlet, Math.Max(next.Reach, piece.TopMetres + (lift.HeadLiftMetres * scale)), piece.Id));
                continue;
            }

            foreach (BuildableId other in touching[next.Piece])
            {
                flowing.Enqueue((other, next.Reach, piece.Id));
            }
        }

        return reaches;
    }
}
