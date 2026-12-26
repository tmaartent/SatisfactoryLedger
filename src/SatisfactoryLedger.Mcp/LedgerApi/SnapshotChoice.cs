using ModelContextProtocol;

namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed class SnapshotChoice(LedgerClient ledger)
{
    public const string IdHelp = "The snapshot's id from list_snapshots; leave it out for the newest.";

    public async Task<SnapshotSummaryResponse> ChooseAsync(string? snapshotId, CancellationToken cancellationToken)
    {
        IReadOnlyList<SnapshotSummaryResponse> newestFirst = await ledger.GetSnapshotsAsync(cancellationToken);
        if (newestFirst.Count == 0)
        {
            throw new McpException("No save has been imported yet: there are no snapshots.");
        }

        return string.IsNullOrWhiteSpace(snapshotId)
            ? newestFirst[0]
            : newestFirst.FirstOrDefault(snapshot => string.Equals(snapshot.Id, snapshotId.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? throw new McpException($"No snapshot has the id \"{snapshotId}\". Call list_snapshots for the ids there are, or leave it out for the newest.");
    }
}
