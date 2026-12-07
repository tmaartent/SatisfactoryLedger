using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Map;

internal sealed record MapMachine(
    string Id,
    string ClassName,
    string? Recipe,
    PositionDocument Position,
    double Yaw,
    IReadOnlyDictionary<string, decimal>? InputContents,
    IReadOnlyDictionary<string, decimal>? OutputContents);