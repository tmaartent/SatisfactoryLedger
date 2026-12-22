using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record TruckStationShape(string Id, string Name, PointResult Place, bool Unloads, bool Fluid, int VehiclePathNetwork, bool Unused);
