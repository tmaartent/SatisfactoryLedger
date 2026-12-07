namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>The design risks of a snapshot (#133), and each kind with its count.</summary>
internal sealed record DesignRisksResponse(IReadOnlyList<DesignRiskResponse> Risks, IReadOnlyList<DesignRiskKindResponse> Kinds);
