namespace SatisfactoryLedger.Catalog.Contracts;

public sealed record CatalogItem(string Id, string Name, bool IsFluid, int StackSize = 0, bool IsGas = false, decimal EnergyMegajoules = 0);
