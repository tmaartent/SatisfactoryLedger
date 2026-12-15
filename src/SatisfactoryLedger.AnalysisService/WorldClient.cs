using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Arrangement;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.AnalysisService;

public sealed class WorldClient(HttpClient http)
{
    public Task<FlowNetworkDocument?> GetFlowNetworkAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/flow-network", FlowNetworkDocument.FromJson, cancellationToken);

    public Task<RailsDocument?> GetRailsDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/rails-document", RailsDocument.FromJson, cancellationToken);

    public Task PutRailsAsync(Guid snapshotId, WorkedOut<RailsResult> rails, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/rails", rails, cancellationToken);

    public Task PutRailsFailureAsync(Guid snapshotId, string error, CancellationToken cancellationToken) =>
        PutFailureAsync($"/internal/world/snapshots/{snapshotId}/rails/failure", error, cancellationToken);

    public Task<PipeLayoutDocument?> GetPipeLayoutDocumentAsync(Guid snapshotId, CancellationToken cancellationToken) =>
        GetToWorkOutAsync($"/internal/world/snapshots/{snapshotId}/pipe-layout-document", PipeLayoutDocument.FromJson, cancellationToken);

    public Task PutPipesAsync(Guid snapshotId, WorkedOut<PipeResult> pipes, CancellationToken cancellationToken) =>
        PutWorkedOutAsync($"/internal/world/snapshots/{snapshotId}/pipes", pipes, cancellationToken);

    public Task PutPipesFailureAsync(Guid snapshotId, string error, CancellationToken cancellationToken) =>
        PutFailureAsync($"/internal/world/snapshots/{snapshotId}/pipes/failure", error, cancellationToken);

    private async Task PutWorkedOutAsync<TResult>(string path, WorkedOut<TResult> result, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(result, SimulationJson.Options), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await http.PutAsync(new Uri(path, UriKind.Relative), content, cancellationToken);
        EnsureStoredOrGone(response);
    }

    private async Task PutFailureAsync(string path, string error, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.PutAsJsonAsync(new Uri(path, UriKind.Relative), new { error }, cancellationToken);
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

    public async Task PutAnalysisAsync(Guid snapshotId, AnalysisResult result, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(result, SimulationJson.Options), Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await http.PutAsync(new Uri($"/internal/world/snapshots/{snapshotId}/analysis", UriKind.Relative), content, cancellationToken);
        EnsureStoredOrGone(response);
    }

    public Task PutFailureAsync(Guid snapshotId, string error, CancellationToken cancellationToken) =>
        PutFailureAsync($"/internal/world/snapshots/{snapshotId}/analysis/failure", error, cancellationToken);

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