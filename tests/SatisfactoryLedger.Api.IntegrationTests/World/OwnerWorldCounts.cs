using System.Net.Http.Json;
using System.Text.Json.Nodes;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class OwnerWorldCounts(LedgerApiFactory api) : IAsyncLifetime
{
    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(Explicit = true)]
    public async Task Count_the_kinds_on_the_owners_save()
    {
        string save = Environment.GetEnvironmentVariable("OWNER_SAVE") ?? throw new InvalidOperationException("OWNER_SAVE isn't set");
        string output = Environment.GetEnvironmentVariable("OWNER_COUNTS_OUT") ?? throw new InvalidOperationException("OWNER_COUNTS_OUT isn't set");
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(save);

        JsonNode pipes = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");
        JsonNode railDesign = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rail-design-risks");
        JsonNode rails = await _client.GetWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/rails");

        List<string> lines = [$"save {Path.GetFileName(save)}", "pipe design risks"];
        lines.AddRange(Counts(pipes));
        lines.Add("rail design risks");
        lines.AddRange(RailDesignCounts(railDesign));
        lines.Add("train risks");
        lines.AddRange(TrainCounts(rails));

        await File.WriteAllLinesAsync(output, lines, TestContext.Current.CancellationToken);
    }

    private static IEnumerable<string> Counts(JsonNode report) =>
        report["kinds"]!.AsArray().Select(kind =>
        {
            string name = kind!["kind"]!.GetValue<string>();
            int unconnected = report["risks"]!.AsArray().Count(part => part!["kind"]!.GetValue<string>() == name && part["unconnected"]!.GetValue<bool>());
            string state = kind["checked"]!.GetValue<bool>() ? "" : "  not checked";
            return $"{name,-30} {kind["count"]!.GetValue<int>(),5}  unconnected {unconnected}{state}";
        });

    private static IEnumerable<string> RailDesignCounts(JsonNode report) =>
        report["kinds"]!.AsArray().Select(kind =>
        {
            string state = kind!["checked"]!.GetValue<bool>() ? "" : "  not checked";
            return $"{kind["kind"]!.GetValue<string>(),-30} {kind["count"]!.GetValue<int>(),5}{state}";
        });

    private static IEnumerable<string> TrainCounts(JsonNode rails)
    {
        List<string> found = [.. rails["trains"]!.AsArray().SelectMany(train => train!["risks"]!.AsArray()).Select(risk => risk!["kind"]!.GetValue<string>())];
        return rails["trainRiskKinds"]!.AsArray().Select(kind =>
        {
            string name = kind!["kind"]!.GetValue<string>();
            string state = kind["checked"]!.GetValue<bool>() ? "" : "  not checked";
            return $"{name,-30} {found.Count(risk => risk == name),5}{state}";
        });
    }
}
