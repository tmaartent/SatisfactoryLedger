using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapProvider(string Id, string ClassName, string? Resource, string? Node, string? Purity, PositionDocument Position, double Yaw);