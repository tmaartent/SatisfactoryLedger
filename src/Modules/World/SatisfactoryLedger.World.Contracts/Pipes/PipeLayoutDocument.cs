namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeLayoutDocument(
    int Version,
    IReadOnlyList<PipePartDocument> Parts,
    IReadOnlyList<PipeLinkDocument> Links,
    IReadOnlyList<PipeNetworkDocument> Networks,
    IReadOnlyList<PipeEndDocument> Ends,
    IReadOnlyList<PipeBuildingDocument> Buildings,
    KnownPipeFacts Known,
    IReadOnlyList<PipePieceDocument> Heights,
    IReadOnlyList<FluidOutputDocument> Outputs,
    IReadOnlyList<PipeEndHeightDocument> EndHeights)
{
    public const int CurrentVersion = 1;
}
