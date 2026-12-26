using System.ComponentModel;

using ModelContextProtocol.Server;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.DesignRisks;
using SatisfactoryLedger.Mcp.LedgerApi;
using SatisfactoryLedger.Mcp.Names;

namespace SatisfactoryLedger.Mcp.Tools;

[McpServerToolType]
internal sealed class LookupTools(LedgerClient ledger, SnapshotChoice snapshots)
{
    private const string LimitHelp = "How many to give at most; 5 when left out.";

    private const string SnapshotIdHelp = "The snapshot's id from list_snapshots; leave it out for the newest.";

    [McpServerTool(Name = "find_trains", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The trains in a snapshot by name. Each with its locomotives, freight wagons and length, whether it's two-headed, its timetable stops " +
        "in order, each leg's length in metres, the legs it can't drive and why, and its train risks, also those where another train holds it up.")]
    public async Task<Found<TrainAnswer>> FindTrainsAsync(
        [Description("The train's name as the game shows it, or part of it, e.g. \"Iron Express\".")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotIdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        RailsResponse rails = (await ledger.GetRailsAsync(snapshot.Id, cancellationToken)).OrThrow("trains");
        return NameSearch.Find(rails.Trains, train => train.Name, name, limit, "train", rails.TrainRisksNotCheckedBecause)
            .Map(train => TrainAnswer.Of(train, DesignRiskFamilies.RisksOf(train, rails)));
    }
}
