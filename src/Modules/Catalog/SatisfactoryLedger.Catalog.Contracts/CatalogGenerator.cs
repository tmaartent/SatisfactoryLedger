namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogGenerator(string Id, decimal PowerMegawatts, decimal SupplementalLitresPerMegajoule, IReadOnlyList<CatalogGeneratorFuel> Fuels);