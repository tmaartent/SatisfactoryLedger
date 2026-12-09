namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record PipeLayout(
    IReadOnlyCollection<PipePart> Parts,
    IReadOnlyCollection<(BuildableId A, BuildableId B)> Links,
    IReadOnlyList<(IReadOnlySet<BuildableId> Pieces, bool IsGasLine)> Networks,
    IReadOnlyCollection<PipeEnd> Ends,
    KnownPipeFacts Known,
    IReadOnlyCollection<PipePiece> Heights,
    IReadOnlyCollection<FluidOutput> Outputs,
    IReadOnlyDictionary<(BuildableId Pipe, BuildableId Next), double> EndHeights);
