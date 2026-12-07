namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>The pipe networks of a world, as the design risks read them (#133).</summary>
/// <param name="Links">Which pieces touch, either way round.</param>
/// <param name="Networks">Each the set of pieces that touch (BR-A6), as the snapshot derives them.</param>
/// <param name="Ends">The buildings at the ends of its pipes.</param>
/// <param name="Known">What the snapshot says about its pieces.</param>
/// <param name="Heights">Each piece as the head lift sees it (BR-A22): its top, a pump's lift, whether it carries gas.</param>
/// <param name="Outputs">Each fluid output, at the height of its pipe's end.</param>
/// <param name="EndHeights">Per pipe and a piece it touches, how high the pipe's end beside that piece is.</param>
public sealed record PipeLayout(
    IReadOnlyCollection<PipePart> Parts,
    IReadOnlyCollection<(BuildableId A, BuildableId B)> Links,
    IReadOnlyList<IReadOnlySet<BuildableId>> Networks,
    IReadOnlyCollection<PipeEnd> Ends,
    KnownPipeFacts Known,
    IReadOnlyCollection<PipePiece> Heights,
    IReadOnlyCollection<FluidOutput> Outputs,
    IReadOnlyDictionary<(BuildableId Pipe, BuildableId Next), double> EndHeights);
