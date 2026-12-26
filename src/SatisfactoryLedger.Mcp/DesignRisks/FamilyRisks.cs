using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed record FamilyRisks(IReadOnlyList<RiskKindResponse> Kinds, string? NotCheckedBecause, IReadOnlyList<DesignRiskAnswer> Risks);
