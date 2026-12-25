using SatisfactoryLedger.Catalog.Domain.GameObjects;

namespace SatisfactoryLedger.Catalog.GameData.Translator;

internal static class SpeedsInTheDronesBlueprint
{
    private static readonly Dictionary<string, decimal> MetresPerSecond = new(StringComparer.Ordinal)
    {
        ["Desc_Fuel_C"] = 50,
        ["Desc_TurboFuel_C"] = 60,
        ["Desc_Battery_C"] = 75,
        ["Desc_PackagedRocketFuel_C"] = 75,
        ["Desc_NuclearFuelRod_C"] = 90,
        ["Desc_PackagedIonizedFuel_C"] = 100,
        ["Desc_PlutoniumFuelRod_C"] = 100,
    };

    public static decimal? Of(ItemId fuel) => MetresPerSecond.TryGetValue(fuel.Id, out decimal speed) ? speed : null;
}
