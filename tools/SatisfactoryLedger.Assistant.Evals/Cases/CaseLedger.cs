using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Web;

using SatisfactoryLedger.World.Tracing;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

internal sealed class CaseLedger(CaseWorld world) : HttpMessageHandler
{
    public const string SnapshotId = "019ac000-0000-7000-8000-000000000001";

    private static readonly JsonSerializerOptions ApiJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static readonly HashSet<string> Fluids = [.. EvalCatalog.Catalog.Items.Where(item => item.IsFluid).Select(item => item.Id)];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string path = request.RequestUri!.AbsolutePath;
        var query = HttpUtility.ParseQueryString(request.RequestUri.Query);
        object? answer = path switch
        {
            "/api/v1/world/snapshots" => new[]
            {
                new { id = SnapshotId, sessionName = "Eval case", savedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero), analysis = "ready" },
            },
            "/api/v1/catalog/items" => GameNames.Docs.Items.Select(item => new { id = item.Key, name = item.Value, form = Fluids.Contains(item.Key) ? "fluid" : "solid", isRawResource = false }),
            "/api/v1/catalog/buildables" => GameNames.Docs.Buildables.Select(buildable => new { id = buildable.Key, name = buildable.Value }),
            "/api/v1/catalog/recipes" => EvalCatalog.Recipes.Select(recipe => new
            {
                id = recipe.Id,
                name = GameNames.Docs.Recipes[recipe.Id],
                buildingId = recipe.BuildingId,
                isAlternate = false,
                inputs = recipe.Inputs.Select(input => Ingredient(input.ItemId, input.AmountPerCycle, recipe.CycleSeconds)),
                outputs = recipe.Outputs.Select(output => Ingredient(output.ItemId, output.AmountPerCycle, recipe.CycleSeconds)),
            }),
            $"/api/v1/world/snapshots/{SnapshotId}/traces/shortage" =>
                SnapshotTraces.Shortage(world.Snapshot, world.Analysis, query["building"]!, query["recipe"], Tiers()),
            $"/api/v1/world/snapshots/{SnapshotId}/traces/blockage" =>
                SnapshotTraces.Blockage(world.Snapshot, world.Analysis, query["building"]!, query["recipe"], Tiers()),
            _ => null,
        };

        return Task.FromResult(answer is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(answer, ApiJson), Encoding.UTF8, "application/json"),
            });
    }

    private static IReadOnlyList<World.Domain.Tracing.TransportTier> Tiers() => SnapshotTraces.Tiers(EvalCatalog.Catalog.TransportTiers);

    private static object Ingredient(string item, decimal amount, decimal seconds) =>
        new { itemId = item, amountPerCycle = amount, rate = new { perMinute = (double)(amount * 60 / seconds) } };
}
