using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DronePortResult(string Id, string Name, PointResult Position);
