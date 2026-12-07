using SatisfactoryLedger.World.Snapshots;
namespace SatisfactoryLedger.World.Analysis;

internal sealed record DronePortFinding(
    string Id,
    string ClassName,
    string Fuel,
    double? Burns,
    double Supplied,
    PositionDocument? Position,
    bool Approximate,
    bool NoDroneRefuels);