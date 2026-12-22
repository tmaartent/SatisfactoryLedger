namespace SatisfactoryLedger.World.Domain;

public sealed record TruckStationRefuelling(FuelBurn Burn, ItemId? OnlyKnownFuel, bool EveryFuelKnown)
{
    public ItemId? FuelWithAnEmptySlot => EveryFuelKnown ? OnlyKnownFuel : null;
}
