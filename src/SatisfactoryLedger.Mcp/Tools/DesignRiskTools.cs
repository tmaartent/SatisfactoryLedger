using System.ComponentModel;

using ModelContextProtocol.Server;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.DesignRisks;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Tools;

[McpServerToolType]
internal sealed class DesignRiskTools(SnapshotChoice snapshots, DesignRiskFamilies designRisks)
{
    [McpServerTool(Name = "get_design_risks_summary", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "A snapshot's design risks in brief: what will fail by design, apart from the findings. Per family (pipe, rail, train, vehiclePath, vehicle, drone), whether its risks " +
        "are ready, still being worked out or failed with the reason; per kind its title, its order (the worst first) and how many there " +
        "are, and why it wasn't checked if it wasn't: not checked is not none. unusedLeftOut counts the risks on unused networks; an unused pipe network is called unconnected. Then use list_design_risks for one family.")]
    public async Task<DesignRisksSummary> GetDesignRisksSummaryAsync(
        [Description(SnapshotChoice.IdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        return await designRisks.SummaryAsync(snapshot.Id, cancellationToken);
    }

    [McpServerTool(Name = "list_design_risks", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The design risks of one family in a snapshot, the worst order first. Each says where it sits in names (\"Iron Express, between " +
        "Coal Mine and Steel Works\"), the trains, vehicles, stations, ports or machines involved, its position in metres and the numbers the ledger worked out. " +
        "risksNotChecked says why the family, or a kind of it, wasn't checked: not checked is not none.")]
    public async Task<DesignRisksPage> ListDesignRisksAsync(
        [Description("The family: pipe, rail, train, vehiclePath, vehicle or drone.")] string family,
        [Description("One kind of the family, as get_design_risks_summary names it; leave it out for all.")] string? kind = null,
        [Description("Also the risks on unused networks, marked unused; an unused pipe network is called unconnected.")] bool includeUnused = false,
        [Description("How many to give at most; 20 when left out.")] int limit = 20,
        [Description(SnapshotChoice.IdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        return await designRisks.ListAsync(snapshot.Id, family, kind, includeUnused, limit, cancellationToken);
    }
}
