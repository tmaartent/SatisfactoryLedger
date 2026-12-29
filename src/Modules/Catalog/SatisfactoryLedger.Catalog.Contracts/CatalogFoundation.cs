namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogFoundation(
    string Id, CatalogFoundationShape Shape, CatalogFoundationTop Top, decimal SizeX, decimal SizeY, decimal Height, decimal Rise);
