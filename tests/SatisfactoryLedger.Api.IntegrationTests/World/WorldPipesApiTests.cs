using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Contracts.Pipes;
using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.Pipes;
using SatisfactoryLedger.World.Results;
using SatisfactoryLedger.World.Snapshots;
using SatisfactoryLedger.World.StoredResults;

using Wolverine;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldPipesApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private static readonly string PipeAfterAPump = WorldClient.Id("Build_PipelineMK2_C_2147177182");

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Snapshot> ImportPipeTestWorldAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        return await _client.ImportSaveAsync(WorldClient.PipeTestWorld);
    }

    private async Task<Snapshot> ImportedAndWorkedOutAsync()
    {
        Snapshot imported = await ImportPipeTestWorldAsync();
        await _client.WaitUntilEverythingIsWorkedOutAsync(imported.Id);
        return imported;
    }

    private async Task<SnapshotDocument> DocumentOfAsync(Guid id)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var snapshot = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().LoadSnapshotAsync(id, TestContext.Current.CancellationToken);
        return snapshot!.Value.Document;
    }

    private static StoredResult PendingPipes(Guid id) => StoredResult.PendingFor(id, ResultKind.Pipes);

    private static StoredResult FailedPipes(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Pipes, Status = AnalysisStatus.Failed, Version = PipeResult.CurrentVersion, Error = "A pipe ran uphill forever",
    };

    private static StoredResult OutdatedPipes(Guid id) => new()
    {
        SnapshotId = id, Kind = ResultKind.Pipes, Status = AnalysisStatus.Ready, Version = PipeResult.CurrentVersion - 1, Content = "{}",
    };

    [Fact]
    public async Task After_an_import_the_design_risks_are_worked_out_in_the_background_and_answered_as_worked_out_on_request()
    {
        Snapshot snapshot = await ImportPipeTestWorldAsync();

        HttpResponseMessage response = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        JsonNode risks = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.NotEmpty(risks["risks"]!.AsArray());
        PipeResult onRequest = PipeResult.Compute(PipeLayoutDocument.From(await DocumentOfAsync(snapshot.Id)));
        JsonSerializerOptions json = api.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(DesignRisksResponse.From(onRequest), json), risks));
    }

    [Fact]
    public async Task The_pipe_result_is_stored_apart_from_the_analysis_with_its_version()
    {
        Snapshot snapshot = await ImportPipeTestWorldAsync();

        await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshot.Id}/design-risks");

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        StoredResult stored = await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Results
            .SingleAsync(result => result.SnapshotId == snapshot.Id && result.Kind == ResultKind.Pipes, TestContext.Current.CancellationToken);
        Assert.Equal((AnalysisStatus.Ready, PipeResult.CurrentVersion), (stored.Status, stored.Version));
        Assert.NotNull(stored.Duration);
        Assert.NotNull(stored.ComputedAt);
    }

    [Fact]
    public async Task While_the_pipe_result_is_pending_the_design_risks_say_so_with_202()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid pending = await api.CopyWithResultsAsync(imported.Id, PendingPipes);

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/design-risks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("pending", body["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task While_the_pipe_result_is_pending_the_map_answers_without_head_lifts()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid pending = await api.CopyWithResultsAsync(imported.Id, PendingPipes);

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{pending}/map", TestContext.Current.CancellationToken))!;

        Assert.NotEmpty(map["conveyors"]!.AsArray());
        Assert.All(map["conveyors"]!.AsArray(), conveyor => Assert.Null(conveyor!["headLift"]));
    }

    [Fact]
    public async Task Once_the_pipe_result_is_stored_the_map_answers_its_head_lifts()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();

        JsonNode map = (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{imported.Id}/map", TestContext.Current.CancellationToken))!;

        JsonNode pipe = map["conveyors"]!.AsArray().Single(conveyor => conveyor!["id"]!.GetValue<string>() == PipeAfterAPump)!;
        Assert.Equal("withinHeadLift", pipe["headLift"]!["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_failed_pipe_result_is_a_problem_with_its_reason_while_the_rails_and_the_analysis_are_unaffected()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid failed = await api.CopyWithResultsAsync(imported.Id, FailedPipes);

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/design-risks", TestContext.Current.CancellationToken);
        HttpResponseMessage rails = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/rails", TestContext.Current.CancellationToken);
        HttpResponseMessage analysis = await _client.GetAsync($"/api/v1/world/snapshots/{failed}/analysis", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        JsonNode problem = (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal(("World.PipesFailed", "A pipe ran uphill forever"), (problem["code"]!.GetValue<string>(), problem["detail"]!.GetValue<string>()));
        Assert.Equal(HttpStatusCode.OK, rails.StatusCode);
    }

    [Fact]
    public async Task A_failure_the_pipes_job_sends_back_is_answered_with_its_reason()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid pending = await api.CopyWithResultsAsync(imported.Id, PendingPipes);

        HttpResponseMessage stored = await _client.PutAsJsonAsync(
            $"/internal/world/snapshots/{pending}/pipes/failure", new { error = "The service ran out of patience" }, TestContext.Current.CancellationToken);
        HttpResponseMessage risks = await _client.GetAsync($"/api/v1/world/snapshots/{pending}/design-risks", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, stored.StatusCode);
        JsonNode problem = (await risks.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("The service ran out of patience", problem["detail"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_pipe_layout_document_World_cant_give_is_a_failed_pipe_result_with_its_reason_while_the_rails_are_unaffected()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid broken = await api.CopyWithResultsAsync(imported.Id, PendingPipes);
        await using (AsyncServiceScope scope = api.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<WorldDbContext>().Snapshots.Where(snapshot => snapshot.Id == broken)
                .ExecuteUpdateAsync(snapshot => snapshot.SetProperty(stored => stored.Content, "{}"), TestContext.Current.CancellationToken);
            await scope.ServiceProvider.GetRequiredService<IMessageBus>().PublishAsync(new SnapshotImported(broken));
        }

        using HttpResponseMessage risks = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{broken}/design-risks");
        HttpResponseMessage rails = await _client.GetAsync($"/api/v1/world/snapshots/{broken}/rails", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, risks.StatusCode);
        JsonNode problem = (await risks.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        Assert.Equal("World.PipesFailed", problem["code"]!.GetValue<string>());
        Assert.StartsWith("Its document couldn't be fetched from World: ", problem["detail"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains("500", problem["detail"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, rails.StatusCode);
    }

    [Fact]
    public async Task Asking_for_the_design_risks_of_a_snapshot_without_a_pipe_result_marks_it_pending_so_the_next_ask_doesnt_send_it_again()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid copy = await api.CopyWithResultsAsync(imported.Id);
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        await db.Results.Where(result => result.SnapshotId == copy && result.Kind == ResultKind.Pipes).ExecuteDeleteAsync(TestContext.Current.CancellationToken);

        HttpResponseMessage response = await _client.GetAsync($"/api/v1/world/snapshots/{copy}/design-risks", TestContext.Current.CancellationToken);
        StoredResult? pipes = await db.Results.AsNoTracking()
            .SingleOrDefaultAsync(result => result.SnapshotId == copy && result.Kind == ResultKind.Pipes, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(pipes);
    }

    [Fact]
    public async Task A_version_1_pipe_result_is_worked_out_again_on_its_first_view_its_counts_with_no_unit()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, id => new StoredResult
        {
            SnapshotId = id, Kind = ResultKind.Pipes, Status = AnalysisStatus.Ready, Version = 1, Content = """{"version":1,"risks":[],"kinds":[],"headLifts":[]}""",
        });

        HttpResponseMessage firstView = await _client.GetAsync($"/api/v1/world/snapshots/{outdated}/design-risks", TestContext.Current.CancellationToken);
        HttpResponseMessage designRisks = await _client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{outdated}/design-risks");

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.OK), (firstView.StatusCode, designRisks.StatusCode));
        JsonNode body = (await designRisks.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
        List<JsonNode?> counts = [.. body["risks"]!.AsArray().SelectMany(risk => risk!["numbers"]!.AsArray()).Where(number => number!["name"]!.GetValue<string>() is "buffers before it" or "buffer before it")];
        Assert.NotEmpty(counts);
        Assert.All(counts, number => Assert.Null(number!["unit"]));
    }

    [Fact]
    public async Task The_pipe_layout_document_is_not_served_again_once_the_pipe_result_is_current()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, OutdatedPipes);

        HttpResponseMessage current = await _client.GetAsync($"/internal/world/snapshots/{imported.Id}/pipe-layout-document", TestContext.Current.CancellationToken);
        HttpResponseMessage toWorkOut = await _client.GetAsync($"/internal/world/snapshots/{outdated}/pipe-layout-document", TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (current.StatusCode, toWorkOut.StatusCode));
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_pipe_layout_document()
    {
        HttpResponseMessage document = await _client.GetAsync($"/internal/world/snapshots/{Guid.NewGuid()}/pipe-layout-document", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, document.StatusCode);
    }

    [Fact]
    public async Task At_startup_every_snapshot_with_its_pipe_result_missing_failed_or_outdated_is_worked_out_again()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, OutdatedPipes);
        Guid failed = await api.CopyWithResultsAsync(imported.Id, FailedPipes);

        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        List<Guid> toAnalyse = await AnalysisRequeue.ToAnalyseAsync(scope.ServiceProvider.GetRequiredService<WorldDbContext>(), TestContext.Current.CancellationToken);

        Assert.Equal(new HashSet<Guid> { outdated, failed }, toAnalyse.ToHashSet());
    }

    [Fact]
    public async Task An_API_that_starts_with_pipe_results_to_work_out_has_them_worked_out()
    {
        Snapshot imported = await ImportedAndWorkedOutAsync();
        Guid outdated = await api.CopyWithResultsAsync(imported.Id, OutdatedPipes);
        Guid failed = await api.CopyWithResultsAsync(imported.Id, FailedPipes);

        await using WebApplicationFactory<Program> restarted = api.WithWebHostBuilder(_ => { });
        restarted.CreateClient();

        await WaitUntilCurrentAsync(outdated, failed);
    }

    private async Task WaitUntilCurrentAsync(params Guid[] snapshots)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(1);
        while (DateTime.UtcNow < giveUp)
        {
            await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
            List<StoredResult> pipes = await db.Results.AsNoTracking()
                .Where(result => snapshots.Contains(result.SnapshotId) && result.Kind == ResultKind.Pipes).ToListAsync(TestContext.Current.CancellationToken);
            if (pipes.Count == snapshots.Length && pipes.All(result => result.IsCurrent))
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The pipe results weren't worked out again within a minute");
    }
}
