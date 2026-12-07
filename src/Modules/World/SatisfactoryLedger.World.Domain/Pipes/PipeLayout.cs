namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>The pipe networks of a world, as the design risks read them (#133).</summary>
/// <param name="Networks">Each the set of pieces that touch (BR-A6), as the snapshot derives them.</param>
/// <param name="Ends">The buildings at the ends of its pipes.</param>
/// <param name="KnowsPumpPower">Whether the snapshot says which pumps have a power line: not before version 16.</param>
public sealed record PipeLayout(
    IReadOnlyCollection<PipePart> Parts,
    IReadOnlyList<IReadOnlySet<BuildableId>> Networks,
    IReadOnlyCollection<PipeEnd> Ends,
    bool KnowsPumpPower);
