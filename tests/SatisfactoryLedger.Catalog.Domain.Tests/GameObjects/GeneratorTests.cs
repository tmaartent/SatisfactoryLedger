using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.Domain.Tests.GameObjects;

[Trait("Rule", "BR-A8")]
public class GeneratorTests
{
    private static readonly ItemId Fuel = ItemId.Of("Desc_LiquidFuel_C");

    private static Generator FuelGenerator() => Generator.Create(GeneratorId.Of("Build_GeneratorFuel_C"), "Fuel-Powered Generator", 250, 0,
        [new GeneratorFuel(Fuel, 750, null, null, 0)]);

    [Fact]
    public void A_generator_produces_power()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Generator.Create(GeneratorId.Of("Build_GeneratorFuel_C"), "Fuel-Powered Generator", 0, 0, []));
    }

    [Fact]
    public void A_fuel_has_energy()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GeneratorFuel(Fuel, 0, null, null, 0));
    }

    [Fact]
    public void A_generator_from_a_newer_game_file_takes_its_power_and_fuels()
    {
        Generator stored = FuelGenerator();
        stored.MarkNoLongerInGame();

        stored.UpdateFromGame(Generator.Create(GeneratorId.Of("Build_GeneratorFuel_C"), "Fuel-Powered Generator", 300, 0,
            [new GeneratorFuel(Fuel, 2_000, null, null, 0)]));

        Assert.Equal((300m, 2_000m, true), (stored.PowerMegawatts, Assert.Single(stored.Fuels).EnergyMegajoules, stored.IsInGame));
    }
}
