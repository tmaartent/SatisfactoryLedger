using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record FuelShare(BuildableId Vehicle, Rate PerMinute);
