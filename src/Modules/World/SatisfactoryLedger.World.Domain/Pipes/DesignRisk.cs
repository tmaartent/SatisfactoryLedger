using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record DesignRisk(
    DesignRiskKind Kind,
    BuildableId Piece,
    IReadOnlyList<BuildableId> Machines,
    bool Unconnected,
    IReadOnlyList<DesignRiskNumber> Numbers,
    SecondaryOutputPlacement? Placement = null) : IRisk<DesignRiskKind>;
