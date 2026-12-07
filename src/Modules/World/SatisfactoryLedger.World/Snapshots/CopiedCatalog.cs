using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record CopiedCatalog(
    IReadOnlyDictionary<string, RecipeDocument> Recipes,
    IReadOnlyDictionary<string, ExtractorDocument> Extractors,
    IReadOnlyDictionary<string, TransportTierDocument> TransportTiers,
    IReadOnlyDictionary<string, ResourceNodeDocument> ResourceNodes,
    IReadOnlyDictionary<string, GeneratorDocument> Generators)
{
    public IReadOnlyDictionary<string, StorageDocument> Storages { get; init; } = new Dictionary<string, StorageDocument>();

    public IReadOnlyDictionary<ItemId, int> StackSizes { get; init; } = new Dictionary<ItemId, int>();

    public Inventory? Depot { get; init; }
}