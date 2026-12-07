namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogGeneratorFuel(string Fuel, decimal EnergyMegajoules, string? Supplemental, string? Byproduct, decimal ByproductPerFuel);