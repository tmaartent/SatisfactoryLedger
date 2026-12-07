using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapBuilding(
    string Id, string ClassName, PositionDocument Position, double Yaw, IReadOnlyDictionary<string, decimal>? Contents, bool IsGenerator);