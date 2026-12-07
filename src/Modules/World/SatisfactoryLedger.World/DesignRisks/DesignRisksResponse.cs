namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>The design risks of a snapshot (#133).</summary>
internal sealed record DesignRisksResponse(IReadOnlyList<DesignRiskResponse> Risks);
