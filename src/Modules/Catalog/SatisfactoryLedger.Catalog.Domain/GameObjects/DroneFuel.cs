namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public sealed record DroneFuel(ItemId Fuel, decimal EnergyMegajoules, decimal? MetresPerSecond = null)
{
    public decimal EnergyMegajoules { get; } = EnergyMegajoules > 0 ? EnergyMegajoules : throw new ArgumentOutOfRangeException(nameof(EnergyMegajoules), EnergyMegajoules, "A fuel has energy");

    public decimal? MetresPerSecond { get; } = MetresPerSecond is null or > 0 ? MetresPerSecond : throw new ArgumentOutOfRangeException(nameof(MetresPerSecond), MetresPerSecond, "A drone flies on a fuel");
}