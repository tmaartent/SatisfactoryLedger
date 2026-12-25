using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.AnalysisService;

public sealed class WorldClient(HttpClient http)
{
    public Task<FlowNetworkDocument?> GetFlowNetworkAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/flow-network", FlowNetworkDocument.FromJson, cancellationToken);

    public Task PutAnalysisAsync(Guid snapshotId, WorkedOut<AnalysisDocument> analysis, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/analysis", analysis, cancellationToken);

    public Task<RailsDocument?> GetRailsDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/rails-document", RailsDocument.FromJson, cancellationToken);

    public Task PutRailsAsync(Guid snapshotId, WorkedOut<RailsResult> rails, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/rails", rails, cancellationToken);

    public Task<PipeLayoutDocument?> GetPipeLayoutDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/pipe-layout-document", PipeLayoutDocument.FromJson, cancellationToken);

    public Task PutPipesAsync(Guid snapshotId, WorkedOut<PipeResult> pipes, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/pipes", pipes, cancellationToken);

    public Task<VehiclePathsDocument?> GetVehiclePathsDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/vehicle-paths-document", VehiclePathsDocument.FromJson, cancellationToken);

    public Task PutVehiclesAsync(Guid snapshotId, WorkedOut<VehiclePathsResult> vehicles, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/vehicles", vehicles, cancellationToken);

    public Task<DronesDocument?> GetDronesDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/drones-document", DronesDocument.FromJson, cancellationToken);

    public Task PutDronesAsync(Guid snapshotId, WorkedOut<DronesResult> drones, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/drones", drones, cancellationToken);

    private async Task PutWorkedOutAsync<TResult>(string path, WorkedOut<TResult> result, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(result, SimulationJson.Options), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await http.PutAsync(new Uri(path, UriKind.Relative), content, cancellationToken);
        EnsureStoredOrGone(response);
    }

    public async Task PutFailureAsync(Guid snapshotId, string kind, string error, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.PutAsJsonAsync(
            new Uri($"/internal/world/snapshots/{snapshotId}/{kind}/failure", UriKind.Relative), new { error }, cancellationToken);
        EnsureStoredOrGone(response);
    }

    private async Task<TDocument?> GetToWorkOutAsync<TDocument>(string path, Func<string, TDocument> fromJson, CancellationToken cancellationToken)
        where TDocument : class
    {
        using HttpResponseMessage response = await http.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return fromJson(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    public async Task<ArrangementProblemDocument?> GetArrangementProblemAsync(Guid arrangementId, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.GetAsync(new Uri($"/internal/world/arrangements/{arrangementId}/problem", UriKind.Relative), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return ArrangementProblemDocument.FromJson(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    public async Task PutArrangementAsync(Guid arrangementId, ArrangementProposalDocument proposal, CancellationToken cancellationToken)
    {
        using var content = new StringContent(proposal.ToJson(), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await http.PutAsync(new Uri($"/internal/world/arrangements/{arrangementId}/proposal", UriKind.Relative), content, cancellationToken);
        EnsureStoredOrGone(response);
    }

    public async Task PutArrangementFailureAsync(Guid arrangementId, string error, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.PutAsJsonAsync(
            new Uri($"/internal/world/arrangements/{arrangementId}/failure", UriKind.Relative), new { error }, cancellationToken);
        EnsureStoredOrGone(response);
    }

    private static void EnsureStoredOrGone(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }
}