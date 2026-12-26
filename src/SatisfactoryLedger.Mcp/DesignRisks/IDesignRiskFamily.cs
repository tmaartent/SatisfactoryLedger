using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal interface IDesignRiskFamily
{
    string Name { get; }

    Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken);
}
