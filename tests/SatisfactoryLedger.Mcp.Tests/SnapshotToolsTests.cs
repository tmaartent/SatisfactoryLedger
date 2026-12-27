using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

public class SnapshotToolsTests
{
    [Fact]
    public async Task Lists_the_snapshots_newest_first_with_their_world_and_whether_they_are_analysed()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement snapshots = await server.CallAsync("list_snapshots");

        Assert.Equal([IronWorld.Newest, IronWorld.Older], snapshots.EnumerateArray().Select(s => s.GetProperty("id").GetString()));
        Assert.Equal("Iron Valley", snapshots[0].GetProperty("world").GetString());
        Assert.Equal("ready", snapshots[0].GetProperty("analysis").GetString());
    }

    [Fact]
    public async Task Sums_up_the_newest_snapshot_when_none_is_named()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement summary = await server.CallAsync("get_findings_summary");

        Assert.Equal(IronWorld.Newest, summary.GetProperty("snapshotId").GetString());
        JsonElement machines = summary.GetProperty("machines");
        Assert.Equal(5, machines.GetProperty("total").GetInt32());
        Assert.Equal(2, machines.GetProperty("starved").GetInt32());
        Assert.Equal(1, summary.GetProperty("bottlenecks").GetInt32());
        Assert.Equal(1, summary.GetProperty("unusedSupply").GetInt32());
    }

    [Fact]
    public async Task Groups_the_machines_below_full_speed_by_building_recipe_and_cause_the_biggest_loss_first()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement groups = (await server.CallAsync("get_findings_summary")).GetProperty("belowFullSpeed");

        JsonElement starved = groups[0];
        Assert.Equal("Constructor", starved.GetProperty("building").GetString());
        Assert.Equal("Iron Plate", starved.GetProperty("recipe").GetString());
        Assert.Equal("starved", starved.GetProperty("status").GetString());
        Assert.Equal(2, starved.GetProperty("machines").GetInt32());
        Assert.Equal(50, starved.GetProperty("averageUtilisationPercent").GetDouble());
        Assert.Equal(50, starved.GetProperty("shortOf").GetProperty("Iron Ingot").GetInt32());
        Assert.Equal(["starved", "noRecipe", "outputBlocked"], groups.EnumerateArray().Select(g => g.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task Says_a_snapshot_is_still_being_analysed_instead_of_giving_findings()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Analysing());

        string error = await server.CallFailingAsync("get_findings_summary");

        Assert.Contains("still being analysed", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_the_snapshots_there_are_when_asked_about_one_that_is_not()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        string error = await server.CallFailingAsync("get_findings_summary", new() { ["snapshotId"] = "99999999-9999-9999-9999-999999999999" });

        Assert.Contains("list_snapshots", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lists_the_bottlenecks_with_what_they_carry_of_their_capacity()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement findings = await server.CallAsync("list_findings", new() { ["kind"] = "bottlenecks" });

        Assert.Equal(1, findings.GetProperty("total").GetInt32());
        JsonElement belt = findings.GetProperty("findings")[0];
        Assert.Equal("Conveyor Belt Mk.3", belt.GetProperty("building").GetString());
        Assert.Equal(270, belt.GetProperty("carriesPerMinute").GetDouble());
        Assert.Equal(270, belt.GetProperty("capacityPerMinute").GetDouble());
        Assert.Equal(30, belt.GetProperty("offeredMorePerMinute").GetDouble());
    }

    [Fact]
    public async Task Lists_the_unused_supply_with_the_item_by_its_in_game_name()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement supply = (await server.CallAsync("list_findings", new() { ["kind"] = "unusedSupply" })).GetProperty("findings")[0];

        Assert.Equal("Miner Mk.2", supply.GetProperty("building").GetString());
        Assert.Equal("Iron Ore", supply.GetProperty("item").GetString());
        Assert.Equal(60, supply.GetProperty("unusedPerMinute").GetDouble());
    }

    [Fact]
    public async Task Points_at_the_design_risks_with_their_total_and_none_of_them()
    {
        await using var server = await LedgerMcpTestServer.StartAsync(IronWorld.Api());

        JsonElement designRisks = (await server.CallAsync("get_findings_summary")).GetProperty("designRisks");

        Assert.Equal(19, designRisks.GetProperty("total").GetInt32());
        Assert.Contains("get_design_risks_summary", designRisks.GetProperty("more").GetString(), StringComparison.Ordinal);
        Assert.False(designRisks.TryGetProperty("risks", out _));
    }

    [Fact]
    public async Task Says_apart_which_design_risks_are_not_counted_yet_and_which_failed()
    {
        await using var pending = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksPending());
        await using var failed = await LedgerMcpTestServer.StartAsync(IronWorld.WithTrainRisksFailed());

        string? whilePending = (await pending.CallAsync("get_findings_summary")).GetProperty("designRisks").GetProperty("more").GetString();
        string? whenFailed = (await failed.CallAsync("get_findings_summary")).GetProperty("designRisks").GetProperty("more").GetString();

        Assert.EndsWith(" Not counted yet: the train risks.", whilePending, StringComparison.Ordinal);
        Assert.EndsWith(" Failed, so not counted: the train risks.", whenFailed, StringComparison.Ordinal);
        Assert.DoesNotContain("Not counted yet", whenFailed, StringComparison.Ordinal);
    }
}
