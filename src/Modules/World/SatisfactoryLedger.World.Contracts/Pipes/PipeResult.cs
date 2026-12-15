namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeResult(
    int Version,
    IReadOnlyList<PipeDesignRiskDocument> Risks,
    IReadOnlyList<DesignRiskKindDocument> Kinds,
    IReadOnlyList<PipeHeadLiftDocument> HeadLifts)
{
    public const int CurrentVersion = 1;
}
