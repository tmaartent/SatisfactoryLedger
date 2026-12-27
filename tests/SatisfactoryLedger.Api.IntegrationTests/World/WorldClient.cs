using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

internal static class WorldClient
{
    public static string Id(string name) => $"Persistent_Level:PersistentLevel.{name}";

    public static readonly string BeltIntoContainer = Id("Build_ConveyorBeltMk1_C_2147276358");

    public static readonly string[] IronPlateMachines =
        [Id("Build_ConstructorMk1_C_2147291547"), Id("Build_SmelterMk1_C_2147301226"), Id("Build_SmelterMk1_C_2147301500")];

    public static Task<HttpResponseMessage> DefineFactoryAsync(this HttpClient client, string world, string name, params string[] machines) =>
        client.PostAsJsonAsync("/api/v1/world/factories", new { world, name, machines }, TestContext.Current.CancellationToken);

    public static Task<HttpResponseMessage> EditFactoryAsync(this HttpClient client, Guid id, string name, params string[] machines) =>
        client.PutAsJsonAsync($"/api/v1/world/factories/{id}", new { name, machines }, TestContext.Current.CancellationToken);

    public const string TestWorld = "Fixtures/Development.sav";

    public const string WorldWithGenerators = "Fixtures/Generators.sav";

    public const string PipeTestWorld = "Fixtures/PipeTestWorld.sav";

    public const string RailTestWorld = "Fixtures/RailTestWorld.sav";

    public const string TruckTestWorld = "Fixtures/TruckTestWorld.sav";

    public static readonly string NuclearPlant = Id("Build_GeneratorNuclear_C_2147427188");

    public static async Task<HttpResponseMessage> PostSaveAsync(this HttpClient client, byte[] save, string fileName = "Development.sav")
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(save), "file", fileName);
        return await client.PostAsync("/api/v1/world/snapshots", form, TestContext.Current.CancellationToken);
    }

    public static Task<HttpResponseMessage> PostSaveAsync(this HttpClient client, string fixture) =>
        client.PostSaveAsync(File.ReadAllBytes(fixture), Path.GetFileName(fixture));

    public static async Task WaitForAnalysisAsync(this HttpClient client, Guid snapshotId)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(1);
        while (DateTime.UtcNow < giveUp)
        {
            Snapshot? snapshot = await client.GetFromJsonAsync<Snapshot>($"/api/v1/world/snapshots/{snapshotId}", TestContext.Current.CancellationToken);
            if (snapshot!.Analysis != "pending")
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"The analysis of snapshot {snapshotId} wasn't ready after a minute");
    }

    public static async Task<HttpResponseMessage> WaitUntilWorkedOutAsync(this HttpClient client, string answer)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(1);
        while (DateTime.UtcNow < giveUp)
        {
            HttpResponseMessage response = await client.GetAsync(answer, TestContext.Current.CancellationToken);
            if (response.StatusCode != System.Net.HttpStatusCode.Accepted)
            {
                return response;
            }

            response.Dispose();
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"{answer} was still being worked out after a minute");
    }

    public static async Task<JsonNode> GetWorkedOutAsync(this HttpClient client, string answer)
    {
        using HttpResponseMessage response = await client.WaitUntilWorkedOutAsync(answer);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonNode>(TestContext.Current.CancellationToken))!;
    }

    public static async Task WaitUntilEverythingIsWorkedOutAsync(this HttpClient client, Guid snapshotId)
    {
        await client.WaitForAnalysisAsync(snapshotId);
        (await client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshotId}/rails")).Dispose();
        (await client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshotId}/design-risks")).Dispose();
        (await client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshotId}/vehicles")).Dispose();
        (await client.WaitUntilWorkedOutAsync($"/api/v1/world/snapshots/{snapshotId}/drones")).Dispose();
    }

    public static async Task<Snapshot> ImportSaveAsync(this HttpClient client, string fixture)
    {
        HttpResponseMessage response = await client.PostSaveAsync(fixture);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Snapshot>(TestContext.Current.CancellationToken))!;
    }
}