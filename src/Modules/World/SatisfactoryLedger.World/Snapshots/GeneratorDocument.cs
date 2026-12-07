using SatisfactoryLedger.Catalog.Contracts;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record GeneratorDocument(string Id, decimal PowerMegawatts, decimal SupplementalLitresPerMegajoule, IReadOnlyList<GeneratorFuelDocument> Fuels)
{
    public static GeneratorDocument From(CatalogGenerator generator) => new(
        generator.Id, generator.PowerMegawatts, generator.SupplementalLitresPerMegajoule,
        [.. generator.Fuels.Select(fuel => new GeneratorFuelDocument(fuel.Fuel, fuel.EnergyMegajoules, fuel.Supplemental, fuel.Byproduct, fuel.ByproductPerFuel))]);
}