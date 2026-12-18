using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Results;

public sealed record RailBuildingShape(string ClassName, PointResult At, double Yaw);
