using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Rails;

internal sealed record RailBuildingResponse(string ClassName, PositionDocument Position, double Yaw);
