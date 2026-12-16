namespace SatisfactoryLedger.SaveTrains;

internal sealed record SavedTrain(string Name, IReadOnlyList<Place> Vehicles)
{
    public double MetresTo(Sign sign) => Vehicles.Min(vehicle => vehicle.MetresTo(sign.At));
}
