namespace SatisfactoryLedger.Catalog.Domain.Import;

public sealed record CatalogEntryChanges<TEntry>(
    IReadOnlyList<TEntry> Added,
    IReadOnlyList<TEntry> Updated,
    IReadOnlyList<TEntry> NoLongerInGame)
{
    public ImportCounts Counts => new(Added.Count, Updated.Count, NoLongerInGame.Count);
}