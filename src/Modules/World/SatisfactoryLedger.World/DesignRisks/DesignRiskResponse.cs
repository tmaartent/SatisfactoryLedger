using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

internal sealed record DesignRiskResponse(DesignRiskKind Kind, string Piece, DesignRiskPosition? Position, IReadOnlyList<DesignRiskMachine> Machines, bool Unconnected, IReadOnlyList<DesignRiskNumber> Numbers, SecondaryOutputPlacement? Placement);

