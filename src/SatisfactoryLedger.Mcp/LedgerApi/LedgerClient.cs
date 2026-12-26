using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using ModelContextProtocol;

namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed class LedgerClient(HttpClient http)
{
    public Task<IReadOnlyList<SnapshotSummaryResponse>> GetSnapshotsAsync(CancellationToken cancellationToken) =>
        GetListAsync<SnapshotSummaryResponse>("/api/v1/world/snapshots", cancellationToken);

    public Task<AnalysisResponse> GetAnalysisAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetAnalysedAsync<AnalysisResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/analysis", "snapshot", cancellationToken);

    public Task<IReadOnlyList<FactoryTrace>> GetFactoriesAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetListAsync<FactoryTrace>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/factories", cancellationToken);

    public Task<FactoryAnalysisResponse> GetFactoryAnalysisAsync(string snapshotId, string factoryId, CancellationToken cancellationToken) =>
        GetAnalysedAsync<FactoryAnalysisResponse>(
            $"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/factories/{Uri.EscapeDataString(factoryId)}/analysis", "factory", cancellationToken);

    public Task<TraceResponse> GetTraceAsync(string snapshotId, string direction, string building, string? recipe, CancellationToken cancellationToken) =>
        GetAnalysedAsync<TraceResponse>(
            $"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/traces/{direction}?building={Uri.EscapeDataString(building)}"
            + (recipe is null ? "" : $"&recipe={Uri.EscapeDataString(recipe)}"),
            "snapshot",
            cancellationToken);

    public Task<WorkedOut<PipeRisksResponse>> GetPipeRisksAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<PipeRisksResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/design-risks", cancellationToken);

    public Task<WorkedOut<LayoutRisksResponse>> GetRailDesignRisksAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<LayoutRisksResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/rail-design-risks", cancellationToken);

    public Task<WorkedOut<RailsResponse>> GetRailsAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<RailsResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/rails", cancellationToken);

    public Task<WorkedOut<LayoutRisksResponse>> GetVehiclePathDesignRisksAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<LayoutRisksResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/vehicle-path-design-risks", cancellationToken);

    public Task<WorkedOut<VehiclesResponse>> GetVehiclesAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<VehiclesResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/vehicles", cancellationToken);

    public Task<WorkedOut<DronesResponse>> GetDronesAsync(string snapshotId, CancellationToken cancellationToken) =>
        GetWorkedOutAsync<DronesResponse>($"/api/v1/world/snapshots/{Uri.EscapeDataString(snapshotId)}/drones", cancellationToken);

    public Task<IReadOnlyList<ItemResponse>> GetItemsAsync(CancellationToken cancellationToken) =>
        GetListAsync<ItemResponse>("/api/v1/catalog/items", cancellationToken);

    public Task<IReadOnlyList<BuildableResponse>> GetBuildablesAsync(CancellationToken cancellationToken) =>
        GetListAsync<BuildableResponse>("/api/v1/catalog/buildables", cancellationToken);

    public Task<IReadOnlyList<RecipeResponse>> GetRecipesAsync(string? produces, CancellationToken cancellationToken) =>
        GetListAsync<RecipeResponse>(
            produces is null ? "/api/v1/catalog/recipes" : $"/api/v1/catalog/recipes?produces={Uri.EscapeDataString(produces)}", cancellationToken);

    public Task<IReadOnlyList<TransportTierResponse>> GetTransportTiersAsync(CancellationToken cancellationToken) =>
        GetListAsync<TransportTierResponse>("/api/v1/catalog/transport-tiers", cancellationToken);

    private async Task<IReadOnlyList<T>> GetListAsync<T>(string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<T>>(JsonSerializerOptions.Web, cancellationToken) ?? [];
    }

    private async Task<WorkedOut<T>> GetWorkedOutAsync<T>(string path, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        switch (response.StatusCode)
        {
            case HttpStatusCode.Accepted:
                return new WorkedOut<T>.Pending();
            case HttpStatusCode.NotFound:
                throw new McpException("No such snapshot.");
            case HttpStatusCode.InternalServerError:
                ProblemResponse? problem = await response.Content.ReadFromJsonAsync<ProblemResponse>(JsonSerializerOptions.Web, cancellationToken);
                return new WorkedOut<T>.Failed(problem?.Detail ?? "The ledger gave no reason.");
            default:
                response.EnsureSuccessStatusCode();
                T answer = await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, cancellationToken)
                    ?? throw new McpException("The ledger gave an empty answer.");
                return new WorkedOut<T>.Ready(answer);
        }
    }

    private async Task<T> GetAnalysedAsync<T>(string path, string what, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        if (response.StatusCode == HttpStatusCode.Accepted)
        {
            throw new McpException($"This {what} is still being analysed. Ask again in a little while.");
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new McpException($"No such {what}.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, cancellationToken)
            ?? throw new McpException($"The ledger gave no findings for this {what}.");
    }
}
