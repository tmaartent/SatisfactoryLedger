using SatisfactoryLedger.World.Snapshots;
namespace SatisfactoryLedger.World.Analysis;

internal sealed record UnusedSupplyFinding(
    string Id,
    string ClassName,
    string Item,
    double Offered,
    double Delivered,
    PositionDocument? Position,
    bool Approximate);