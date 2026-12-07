namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogDronePort(string Id, decimal TripEnergyMegajoules, decimal TripEnergyPerMetreMegajoules, IReadOnlyList<CatalogDroneFuel> Fuels);