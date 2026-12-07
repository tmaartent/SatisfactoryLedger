namespace SatisfactoryLedger.Catalog.Domain.Import;

public sealed record CatalogImportId
{
    private CatalogImportId(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; }

    public static CatalogImportId New() => new(Guid.CreateVersion7());

    public static CatalogImportId Of(Guid id) => new(id);
}