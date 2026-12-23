using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public abstract record FuelNeed
{
    private FuelNeed(TruckStation station) => Station = station;

    public TruckStation Station { get; }

    public sealed record Known(TruckStation At, ItemId Fuel, IReadOnlyList<FuelShare> Shares) : FuelNeed(At)
    {
        public Rate PerMinute { get; } = Shares.Aggregate(Rate.Zero, (sum, share) => sum + share.PerMinute);
    }

    public sealed record NotKnown(TruckStation At, FuelNeedUnknown Why) : FuelNeed(At);
}
