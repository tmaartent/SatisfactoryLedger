namespace SatisfactoryLedger.Catalog.Contracts;

public interface ICatalogQueries
{
    Task<IReadOnlyList<CatalogRecipe>> GetRecipesAsync(IReadOnlyCollection<string> recipeIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogItem>> GetItemsAsync(IReadOnlyCollection<string> itemIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogResourceNode>> GetResourceNodesAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogExtractor>> GetExtractorsAsync(IReadOnlyCollection<string> extractorIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogTransportTier>> GetTransportTiersAsync(IReadOnlyCollection<string> tierIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogTransportTier>> GetAllTransportTiersAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogFootprint>> GetFootprintsAsync(IReadOnlyCollection<string> buildingIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogGenerator>> GetGeneratorsAsync(IReadOnlyCollection<string> generatorIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogDronePort>> GetDronePortsAsync(IReadOnlyCollection<string> dronePortIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogStorage>> GetStoragesAsync(IReadOnlyCollection<string> storageIds, CancellationToken cancellationToken);

    Task<CatalogFoundations> GetFoundationsAsync(IReadOnlyCollection<string> foundationIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogPump>> GetPumpsAsync(IReadOnlyCollection<string> pumpIds, CancellationToken cancellationToken);
}