namespace SatisfactoryLedger.World.Snapshots;

internal sealed record GeneratorFuelDocument(string Fuel, decimal EnergyMegajoules, string? Supplemental, string? Byproduct, decimal ByproductPerFuel);