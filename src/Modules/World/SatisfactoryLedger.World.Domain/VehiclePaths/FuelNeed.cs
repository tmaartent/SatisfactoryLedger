using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record FuelNeed(TruckStation Station, ItemId? Fuel, IReadOnlyList<FuelShare> Shares)
{
    public FuelNeedUnknown? Unknown { get; init; }

    public Rate PerMinute { get; } = Shares.Aggregate(Rate.Zero, (sum, share) => sum + share.PerMinute);
}
