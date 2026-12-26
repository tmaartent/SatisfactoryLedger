using SatisfactoryLedger.World.Contracts.VehiclePaths;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Vehicles;

internal sealed record VehiclePathDesignRiskResponse(
    VehiclePathDesignRiskKind Kind,
    string SitsAt,
    IReadOnlyList<string> Paths,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    bool Unused,
    string? Station,
    DeadEndWay? Way,
    NearestStationResponse? NearestStation);
