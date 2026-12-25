using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeDesignRiskDocument(
    DesignRiskKind Kind,
    string Piece,
    PipePositionDocument Position,
    IReadOnlyList<DesignRiskMachineDocument> Machines,
    bool Unconnected,
    IReadOnlyList<DesignRiskNumberDocument> Numbers,
    SecondaryOutputPlacement? Placement = null);
