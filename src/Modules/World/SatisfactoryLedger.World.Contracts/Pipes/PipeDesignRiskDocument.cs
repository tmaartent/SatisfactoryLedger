using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeDesignRiskDocument(
    DesignRiskKind Kind,
    string Piece,
    string PieceClassName,
    PipePositionDocument Position,
    IReadOnlyList<DesignRiskMachineDocument> Machines,
    bool Unused,
    IReadOnlyList<DesignRiskNumberDocument> Numbers,
    SecondaryOutputPlacement? Placement = null);
