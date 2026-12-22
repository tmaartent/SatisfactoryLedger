namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record IntersectionGroup(IReadOnlyList<PathBlock> Blocks)
{
    public IReadOnlySet<BuildableId> Paths { get; } = Blocks.Select(block => block.Path).ToHashSet();
}
