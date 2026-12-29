namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogFoundations(bool KnowsAny, IReadOnlyList<CatalogFoundation> Found);
