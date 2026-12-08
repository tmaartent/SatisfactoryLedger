namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record NeedlessPart(
    NeedlessPartKind Kind,
    BuildableId Piece,
    IReadOnlyList<BuildableId> Machines,
    bool Unconnected,
    IReadOnlyList<DesignRiskNumber> Numbers);
