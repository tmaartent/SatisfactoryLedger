using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Results;

public sealed record VehicleShape(string Id, VehicleType Type, PointResult Place, double Yaw);
