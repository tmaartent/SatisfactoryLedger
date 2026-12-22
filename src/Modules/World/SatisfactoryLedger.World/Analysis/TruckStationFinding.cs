using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Analysis;

internal sealed record TruckStationFinding(
    string Id,
    string ClassName,
    string Fuel,
    double? Burns,
    double Supplied,
    PositionDocument? Position,
    bool Approximate,
    bool NoVehicleRefuels);
