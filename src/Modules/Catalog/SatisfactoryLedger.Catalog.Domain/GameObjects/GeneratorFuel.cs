namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record GeneratorFuel(ItemId Fuel, decimal EnergyMegajoules, ItemId? Supplemental, ItemId? Byproduct, decimal ByproductPerFuel)
{
    public decimal EnergyMegajoules { get; } = EnergyMegajoules > 0 ? EnergyMegajoules : throw new ArgumentOutOfRangeException(nameof(EnergyMegajoules), EnergyMegajoules, "A fuel has energy");
}