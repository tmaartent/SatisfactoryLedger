using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class OwnerWorldTimes(LedgerApiFactory api) : IAsyncLifetime
{
    private const int TimesAsked = 15;

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact(Explicit = true)]
    public async Task Time_the_answers_on_the_owners_save()
    {
        string save = Environment.GetEnvironmentVariable("OWNER_SAVE") ?? throw new InvalidOperationException("OWNER_SAVE isn't set");
        string output = Environment.GetEnvironmentVariable("OWNER_TIMES_OUT") ?? throw new InvalidOperationException("OWNER_TIMES_OUT isn't set");
        await _client.ImportAsync(CatalogClient.GameFile);
        await _client.ImportResourceNodesAsync();
        Snapshot snapshot = await _client.ImportSaveAsync(save);
        await _client.WaitUntilEverythingIsWorkedOutAsync(snapshot.Id);

        List<string> lines = [$"save {Path.GetFileName(save)}, each {TimesAsked} times after a first one"];
        lines.Add(await DefineTheOwnersFactoriesAsync(snapshot.SessionName));
        foreach (string answer in new[] { "map", "foundations", "factories" })
        {
            lines.Add(await TimeOfAnswerAsync(answer, $"/api/v1/world/snapshots/{snapshot.Id}/{answer}"));
        }

        lines.Add(await TimeOfSlabsAsync(snapshot.Id));
        await File.WriteAllLinesAsync(output, lines, TestContext.Current.CancellationToken);
    }

    private async Task<string> DefineTheOwnersFactoriesAsync(string world)
    {
        if (Environment.GetEnvironmentVariable("OWNER_FACTORIES") is not { Length: > 0 } file)
        {
            return "no factories defined";
        }

        Factory[] factories = JsonSerializer.Deserialize<Factory[]>(
            await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken), JsonSerializerOptions.Web)!;
        List<string> refused = [];
        foreach (Factory factory in factories)
        {
            using HttpResponseMessage defined = await _client.DefineFactoryAsync(world, factory.Name, [.. factory.Machines.Select(machine => machine.Id)]);
            if (!defined.IsSuccessStatusCode)
            {
                refused.Add($"{factory.Name} ({(int)defined.StatusCode})");
            }
        }

        return $"{factories.Length - refused.Count} factories defined, {refused.Count} refused {string.Join(", ", refused)}";
    }

    private async Task<string> TimeOfAnswerAsync(string answer, string url)
    {
        byte[] sent = [];
        string times = await TimesOfAsync(async () => sent = await AskAsync(url));
        using var unpacked = new MemoryStream();
        await using (var brotli = new BrotliStream(new MemoryStream(sent), CompressionMode.Decompress))
        {
            await brotli.CopyToAsync(unpacked, TestContext.Current.CancellationToken);
        }

        if (Environment.GetEnvironmentVariable("OWNER_ANSWERS") is { Length: > 0 } folder)
        {
            await File.WriteAllBytesAsync(Path.Combine(folder, $"{answer}.json"), unpacked.ToArray(), TestContext.Current.CancellationToken);
        }

        return $"{answer,-14} {times}  {sent.Length / 1e6:F2} MB sent, {unpacked.Length / 1e6:F2} MB unpacked";
    }

    private async Task<byte[]> AskAsync(string url)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.AcceptEncoding.ParseAdd("br");
        using HttpResponseMessage response = await _client.SendAsync(request, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    private async Task<string> TimeOfSlabsAsync(Guid snapshot)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        WorldDbContext db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        string stored = (await db.Snapshots.Where(found => found.Id == snapshot).Select(found => found.Foundations).SingleAsync(TestContext.Current.CancellationToken))!;
        FoundationsDocument foundations = FoundationsDocument.FromJson(stored);
        IReadOnlyList<int?> slabs = [];
        string times = await TimesOfAsync(() =>
        {
            slabs = [.. foundations.WithSlabs().Classes.SelectMany(ofClass => ofClass.Pieces).Select(piece => piece.Slab)];
            return Task.CompletedTask;
        });
        return $"{"slabs alone",-14} {times}  {slabs.Count} pieces, {slabs.Max() + 1 ?? 0} slabs, {slabs.Count(slab => slab is null)} pieces without one";
    }

    private static async Task<string> TimesOfAsync(Func<Task> work)
    {
        double first = await TimeAsync(work);
        List<double> later = [];
        for (int time = 0; time < TimesAsked; time++)
        {
            later.Add(await TimeAsync(work));
        }

        later.Sort();
        return $"median {later[TimesAsked / 2],5:F0} ms ({later[0]:F0} to {later[^1]:F0}, first {first:F0})";
    }

    private static async Task<double> TimeAsync(Func<Task> work)
    {
        long start = Stopwatch.GetTimestamp();
        await work();
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
}
