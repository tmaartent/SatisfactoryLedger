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

        JsonNode report = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot.Id}/design-risks", TestContext.Current.CancellationToken))!;

        List<string> lines = [$"save {Path.GetFileName(save)}"];
        lines.AddRange(Counts(report, "kinds", "risks", "risk"));
        lines.AddRange(Counts(report, "needlessKinds", "needlessParts", "needless"));
        await File.WriteAllLinesAsync(output, lines, TestContext.Current.CancellationToken);
    }

    private static IEnumerable<string> Counts(JsonNode report, string kinds, string parts, string label) =>
        report[kinds]?.AsArray().Select(kind =>
        {
            string name = kind!["kind"]!.GetValue<string>();
            int unconnected = report[parts]!.AsArray().Count(part => part!["kind"]!.GetValue<string>() == name && part["unconnected"]!.GetValue<bool>());
            string state = kind["checked"]!.GetValue<bool>() ? "" : "  not checked";
            return $"{label,-8} {name,-30} {kind["count"]!.GetValue<int>(),5}  unconnected {unconnected}{state}";
        }) ?? [];
}
