using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.Rails;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapVehicle(string Id, VehicleType Type, TrackPosition Place, double Yaw);
