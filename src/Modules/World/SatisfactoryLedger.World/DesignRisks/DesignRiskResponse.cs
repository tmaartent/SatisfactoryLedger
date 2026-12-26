using SatisfactoryLedger.World.Contracts.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskResponse(
    DesignRiskKind Kind,
    string Piece,
    string PieceClassName,
    DesignRiskPosition Position,
    IReadOnlyList<DesignRiskMachine> Machines,
    bool Unconnected,
    IReadOnlyList<DesignRiskNumber> Numbers,
    SecondaryOutputPlacement? Placement);
