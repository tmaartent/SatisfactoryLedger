namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record DroneFuel(ItemId Fuel, decimal EnergyMegajoules)
{
    public decimal EnergyMegajoules { get; } = EnergyMegajoules > 0 ? EnergyMegajoules : throw new ArgumentOutOfRangeException(nameof(EnergyMegajoules), EnergyMegajoules, "A fuel has energy");
}