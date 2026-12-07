namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>The pipe networks of a world, as the design risks read them (#133).</summary>
/// <param name="Links">Which pieces touch, either way round.</param>
/// <param name="Networks">Each the set of pieces that touch (BR-A6), as the snapshot derives them.</param>
/// <param name="Ends">The buildings at the ends of its pipes.</param>
/// <param name="Known">What the snapshot says about its pieces.</param>
public sealed record PipeLayout(
    IReadOnlyCollection<PipePart> Parts,
    IReadOnlyCollection<(BuildableId A, BuildableId B)> Links,
    IReadOnlyList<IReadOnlySet<BuildableId>> Networks,
    IReadOnlyCollection<PipeEnd> Ends,
    KnownPipeFacts Known);
