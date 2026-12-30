using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Analysis;
using SatisfactoryLedger.World.Foundations;
using SatisfactoryLedger.World.Persistence;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.StoredResults;
using SatisfactoryLedger.World.Contracts.Analysis;

using Wolverine.EntityFrameworkCore;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed class ImportSaveHandler(IDbContextOutbox<WorldDbContext> outbox, ICatalogQueries catalog, TimeProvider clock)
{
    public async Task<StoredSnapshot> HandleAsync(ImportSaveCommand command, CancellationToken cancellationToken)
    {
        SavedWorld saved = SaveFileReader.Read(command.Save);

        SnapshotDocument document = SnapshotDocument.Create(saved, await CopyCatalogAsync(saved, cancellationToken));

        CatalogFoundations foundationsKnown = await catalog.GetFoundationsAsync(
            [.. saved.LightweightPieces.Select(piece => piece.ClassName).Distinct()], cancellationToken);

        var snapshot = new StoredSnapshot
        {
            Id = Guid.CreateVersion7(),
            SessionName = saved.Info.SessionName,
            GameBuild = saved.Info.GameBuild,
            SavedAt = new DateTimeOffset(DateTime.SpecifyKind(saved.Info.SavedAtUtc, DateTimeKind.Utc)),
            ImportedAt = clock.GetUtcNow(),
            Counts = document.Counts(),
            UnknownRecipes = [.. document.UnknownRecipes],
            Unsupported = [.. document.Unsupported],
            Content = document.ToJson(),
            Foundations = FoundationsDocument.Create(saved.LightweightPieces, foundationsKnown).ToJson(),
        };

        outbox.DbContext.Snapshots.Add(snapshot);
        outbox.DbContext.Results.AddRange(ResultKinds.All.Select(kind => StoredResult.PendingFor(snapshot.Id, kind)));
        await outbox.PublishAsync(new SnapshotImported(snapshot.Id));
        await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        return snapshot;
    }

    private async Task<CatalogCopy> CopyCatalogAsync(SavedWorld saved, CancellationToken cancellationToken)
    {
        string[] recipes = [.. saved.Buildables.OfType<SavedMachine>().Select(machine => machine.Recipe).OfType<string>().Distinct()];
        string[] extractors = [.. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.ClassName).Distinct()];
        string[] tiers = [.. saved.Buildables.OfType<SavedLogistics>().Select(logistics => logistics.ClassName).Distinct()];
        string[] nodes = [.. saved.Buildables.OfType<SavedProvider>().Select(provider => provider.Node).OfType<string>().Distinct()];
        string[] classes = [.. saved.Buildables.Select(buildable => buildable.ClassName).Union(SavedDroneLayout.PortClassesOf(saved.Drones))];

        IReadOnlyList<CatalogRecipe> recipesKnown = await catalog.GetRecipesAsync(recipes, cancellationToken);
        IReadOnlyList<CatalogResourceNode> nodesKnown = await catalog.GetResourceNodesAsync(nodes, cancellationToken);
        IReadOnlyList<CatalogGenerator> generators = await catalog.GetGeneratorsAsync(
            [.. saved.Buildables.OfType<SavedConsumer>().Select(consumer => consumer.ClassName).Distinct()], cancellationToken);
        HashSet<string> items = SnapshotDocument.ItemsUsed(
            saved,
            recipesKnown.Select(RecipeDocument.From),
            nodesKnown.Select(node => new ResourceNodeDocument(node.Name, node.Resource, node.Purity)),
            generators.Select(GeneratorDocument.From));
        items.UnionWith(SnapshotDocument.ItemsHeld(saved));
        items.UnionWith(SavedVehiclePathLayout.FuelsOf(saved.VehiclePaths));

        return new CatalogCopy(
            recipesKnown,
            await catalog.GetExtractorsAsync(extractors, cancellationToken),
            await catalog.GetTransportTiersAsync(tiers, cancellationToken),
            nodesKnown,
            await catalog.GetItemsAsync(items, cancellationToken),
            await catalog.GetFootprintsAsync([.. saved.DrawnClasses], cancellationToken),
            generators,
            await catalog.GetDronePortsAsync(classes, cancellationToken),
            await catalog.GetStoragesAsync(classes, cancellationToken),
            await catalog.GetPumpsAsync(classes, cancellationToken));
    }
}