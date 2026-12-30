using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

using SatisfactoryLedger.Api.IntegrationTests.Catalog;
using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.Api.IntegrationTests.World;

public sealed class WorldFoundationsApiTests(LedgerApiFactory api) : IAsyncLifetime
{
    private const string BeforeFoundations = "20261224141032_AnalysisIsAStoredResult";

    private readonly HttpClient _client = api.CreateClient();

    public async ValueTask InitializeAsync() => await api.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_snapshot_has_its_foundations_and_ramps_with_their_shape_place_and_rotation()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TruckTestWorld);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);

        Assert.Equal("held", StatusOf(foundations));
        Assert.Equal(
            [("flat", 100, 0, 2), ("flat", 400, 0, 3204), ("ramp", 200, 200, 12), ("ramp", 400, 400, 2)],
            foundations["shapes"]!.AsArray().Select((shape, number) => (
                shape!["shape"]!.GetValue<string>(), shape["height"]!.GetValue<int>(), shape["rise"]!.GetValue<int>(),
                PiecesOf(foundations).Count(piece => piece!["shape"]!.GetValue<int>() == number))));
    }

    [Fact]
    public async Task A_foundation_lies_where_the_save_says()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);

        Assert.Equal(239, PiecesOf(foundations).Count);
        JsonNode first = PiecesOf(foundations)[0]!;
        Assert.Equal((256_000, -198_400, 3_500), (first["x"]!.GetValue<double>(), first["y"]!.GetValue<double>(), first["z"]!.GetValue<double>()));
        JsonNode rotation = foundations["rotations"]![first["rotation"]!.GetValue<int>()]!;
        Assert.Equal((0, 0, 0.70711, 0.70711), (
            rotation["x"]!.GetValue<double>(), rotation["y"]!.GetValue<double>(), rotation["z"]!.GetValue<double>(), rotation["w"]!.GetValue<double>()));
    }

    [Trait("Rule", "BR-W15")]
    [Fact]
    public async Task A_ramp_has_the_slab_at_its_foot_and_a_foundation_the_one_it_is_part_of()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TruckTestWorld);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);

        int[] ramps = [.. foundations["shapes"]!.AsArray().Index().Where(shape => shape.Item!["shape"]!.GetValue<string>() == "ramp").Select(shape => shape.Index)];
        ILookup<bool, int?> slabs = PiecesOf(foundations).ToLookup(piece => ramps.Contains(piece!["shape"]!.GetValue<int>()), piece => piece!["slab"]?.GetValue<int>());
        const int ground = 0;
        const int deckAtTheTopOfTheRamps = 1;
        Assert.Equal(3204, slabs[false].Count(slab => slab == ground));
        Assert.Equal(2, slabs[false].Count(slab => slab == deckAtTheTopOfTheRamps));
        Assert.Equal([7636.9, 8436.9], foundations["slabTops"]!.AsArray().Select(top => top!.GetValue<double>()));
        Assert.Equal(Enumerable.Repeat<int?>(ground, 14), slabs[true]);
    }

    [Trait("Rule", "BR-W15")]
    [Fact]
    public async Task Foundations_that_do_not_touch_are_separate_slabs()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);

        Assert.Equal([16, 223], PiecesOf(foundations).CountBy(piece => piece!["slab"]!.GetValue<int>()).Select(slab => slab.Value).Order());
    }

    [Fact]
    public async Task A_piece_whose_class_the_catalog_does_not_know_as_a_foundation_is_left_out()
    {
        await ImportGameFileWithoutAsync(className => className == "Build_Foundation_8x1_01_C");
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);

        Assert.Equal(2731, PiecesOf(await GetFoundationsAsync(snapshot.Id)).Count);
    }

    [Fact]
    public async Task A_save_imported_with_a_catalog_that_knew_no_foundations_says_so()
    {
        await ImportGameFileWithoutAsync(_ => true);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);
        await _client.ImportAsync(CatalogClient.GameFile);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);

        Assert.Equal("unknownToTheCatalog", StatusOf(foundations));
        Assert.Empty(PiecesOf(foundations));
    }

    [Fact]
    public async Task A_snapshot_from_before_foundations_were_read_stays_and_says_so()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);

        await ForgetFoundationsAsync(snapshot);

        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);
        Assert.Equal("olderSnapshot", StatusOf(foundations));
        Assert.Empty(PiecesOf(foundations));
    }

    private async Task ForgetFoundationsAsync(Snapshot snapshot)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await _client.WaitUntilEverythingIsWorkedOutAsync(snapshot.Id);
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        WorldDbContext db = scope.ServiceProvider.GetRequiredService<WorldDbContext>();
        IMigrator migrator = db.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync(BeforeFoundations, cancellationToken);
        }
        finally
        {
            await migrator.MigrateAsync(targetMigration: null, cancellationToken);
        }
    }

    private static readonly string PackagerUnderTwoSlabs = WorldClient.Id("Build_Packager_C_2147186876");

    private static readonly string PackagerUnderTwoOthers = WorldClient.Id("Build_Packager_C_2147419112");

    private async Task<(Snapshot Snapshot, Factory Factory)> DefinePackagingAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);
        HttpResponseMessage defined = await _client.DefineFactoryAsync(snapshot.SessionName, "Packaging", PackagerUnderTwoSlabs);
        defined.EnsureSuccessStatusCode();
        return (snapshot, (await defined.Content.ReadFromJsonAsync<Factory>(TestContext.Current.CancellationToken))!);
    }

    private async Task<int[]> SlabsOfTheFactoryAsync(Snapshot snapshot) => (await TheFactoryInAsync(snapshot)).Slabs;

    [Trait("Rule", "BR-W15")]
    [Fact]
    public async Task A_factory_has_the_slabs_over_its_machines_by_their_number_and_others_once_it_is_edited()
    {
        (Snapshot snapshot, Factory factory) = await DefinePackagingAsync();
        JsonNode foundations = await GetFoundationsAsync(snapshot.Id);
        async Task<IEnumerable<(double Y, double Top)>> ItsSlabsAsync() =>
            from slab in await SlabsOfTheFactoryAsync(snapshot)
            from piece in PiecesOf(foundations)
            where piece!["slab"]?.GetValue<int>() == slab
            select (piece["y"]!.GetValue<double>(), foundations["slabTops"]![slab]!.GetValue<double>());

        Assert.Equal([(-61152.9, 89.3), (-61152.9, 189.3)], await ItsSlabsAsync());

        (await _client.EditFactoryAsync(factory.Id, "Packaging", PackagerUnderTwoOthers)).EnsureSuccessStatusCode();

        Assert.Equal([(-64352.9, 89.3), (-64352.9, 189.3)], await ItsSlabsAsync());
    }

    [Fact]
    public async Task A_factory_has_no_slabs_in_a_snapshot_from_before_foundations_were_read()
    {
        (Snapshot snapshot, _) = await DefinePackagingAsync();

        await ForgetFoundationsAsync(snapshot);

        Assert.Empty(await SlabsOfTheFactoryAsync(snapshot));
    }

    private static readonly string[] RefineriesUnderDecks =
        [.. new[] { "2147345760", "2147318851", "2147227986", "2147255085", "2147170572" }.Select(number => WorldClient.Id($"Build_OilRefinery_C_{number}"))];

    private async Task<(Snapshot Snapshot, Factory Factory)> DefineRefiningAsync()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.PipeTestWorld);
        HttpResponseMessage defined = await _client.DefineFactoryAsync(snapshot.SessionName, "Refining", RefineriesUnderDecks);
        defined.EnsureSuccessStatusCode();
        return (snapshot, (await defined.Content.ReadFromJsonAsync<Factory>(TestContext.Current.CancellationToken))!);
    }

    private async Task<FactoryTrace> TheFactoryInAsync(Snapshot snapshot) =>
        Assert.Single(await _client.GetAsync<FactoryTrace[]>($"/api/v1/world/snapshots/{snapshot.Id}/factories"));

    [Trait("Rule", "BR-W16")]
    [Fact]
    public async Task A_factory_has_its_floors_from_the_ground_up_and_they_follow_its_edits_without_an_import()
    {
        (Snapshot snapshot, Factory factory) = await DefineRefiningAsync();

        Floor[] floors = (await TheFactoryInAsync(snapshot)).Floors;

        Assert.Equal([(1, -1610.7), (2, -810.7), (3, -310.7)], floors.Select(floor => (floor.Number, floor.Height)));
        Assert.Equal([[0], [48, 49, 93, 94], [127, 133]], floors.Select(floor => floor.Slabs));
        Assert.Subset(floors[0].Buildings.ToHashSet(), RefineriesUnderDecks.ToHashSet());

        (await _client.EditFactoryAsync(factory.Id, "Refining", RefineriesUnderDecks[0])).EnsureSuccessStatusCode();
        Assert.Empty((await TheFactoryInAsync(snapshot)).Floors);

        (await _client.EditFactoryAsync(factory.Id, "Refining", RefineriesUnderDecks)).EnsureSuccessStatusCode();
        Assert.Equal(3, (await TheFactoryInAsync(snapshot)).Floors.Length);
    }

    [Trait("Rule", "BR-W16")]
    [Fact]
    public async Task A_factory_has_no_floors_in_a_snapshot_from_before_foundations_were_read()
    {
        (Snapshot snapshot, _) = await DefineRefiningAsync();

        await ForgetFoundationsAsync(snapshot);

        FactoryTrace factory = await TheFactoryInAsync(snapshot);
        Assert.Empty(factory.Floors);
        Assert.Null(factory.Roof);
    }

    [Fact]
    public async Task An_unknown_snapshot_has_no_foundations()
    {
        Assert.Equal(HttpStatusCode.NotFound, await StatusCodeOfAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task A_deleted_snapshot_is_gone_with_its_foundations()
    {
        await _client.ImportAsync(CatalogClient.GameFile);
        Snapshot snapshot = await _client.ImportSaveAsync(WorldClient.TestWorld);
        await _client.WaitForAnalysisAsync(snapshot.Id);

        (await _client.DeleteAsync($"/api/v1/world/snapshots/{snapshot.Id}", TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, await StatusCodeOfAsync(snapshot.Id));
    }

    private async Task ImportGameFileWithoutAsync(Func<string, bool> leftOut)
    {
        JsonNode gameFile = JsonNode.Parse(await File.ReadAllTextAsync(CatalogClient.GameFile, Encoding.Unicode, TestContext.Current.CancellationToken))!;
        foreach (JsonArray classes in gameFile.AsArray()
            .Where(group => group!["NativeClass"]!.GetValue<string>() is var native
                && (native.Contains("FGBuildableFoundationLightweight", StringComparison.Ordinal) || native.Contains("FGBuildableRampLightweight", StringComparison.Ordinal)))
            .Select(group => group!["Classes"]!.AsArray()))
        {
            classes.RemoveAll(entry => leftOut(entry!["ClassName"]!.GetValue<string>()));
        }

        (await _client.PostImportAsync(gameFile)).EnsureSuccessStatusCode();
    }

    private async Task<JsonNode> GetFoundationsAsync(Guid snapshot) =>
        (await _client.GetFromJsonAsync<JsonNode>($"/api/v1/world/snapshots/{snapshot}/foundations", TestContext.Current.CancellationToken))!;

    private async Task<HttpStatusCode> StatusCodeOfAsync(Guid snapshot) =>
        (await _client.GetAsync($"/api/v1/world/snapshots/{snapshot}/foundations", TestContext.Current.CancellationToken)).StatusCode;

    private static string StatusOf(JsonNode foundations) => foundations["status"]!.GetValue<string>();

    private static JsonArray PiecesOf(JsonNode foundations) => foundations["pieces"]!.AsArray();
}
