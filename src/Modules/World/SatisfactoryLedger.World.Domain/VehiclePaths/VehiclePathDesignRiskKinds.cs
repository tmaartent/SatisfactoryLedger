using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehiclePathDesignRiskKinds
{
    public const string NotCheckedWithoutVehiclePaths = "The snapshot doesn't hold the vehicle paths: import the save again to check this.";

    private static readonly Uri WhatTheTruckTestWorldShowed = new("https://github.com/tmaartent/SatisfactoryLedger/issues/383");

    public static RiskKindRanking<VehiclePathDesignRiskKind, VehiclePathDesignRiskOrder> Ranking { get; } = new(Of);

    public static RiskKindRow<VehiclePathDesignRiskOrder> Of(VehiclePathDesignRiskKind kind) => kind switch
    {
        VehiclePathDesignRiskKind.StationOffThePaths => new(
            "Station off the paths",
            "No vehicle path joins this truck station, so the game doesn't offer it in the vehicle menu and no vehicle can stop there. A path that only passes close by doesn't count. Lay a path that snaps onto the station.",
            "Truck Test World, E1 and V4",
            VehiclePathDesignRiskOrder.StopsVehicles,
            WhatTheTruckTestWorldShowed),
        VehiclePathDesignRiskKind.DeadEnd => new(
            "Dead end",
            "Vehicle paths run one way, and here they only arrive or only leave. Where they only arrive, a vehicle can't drive on; where they only leave, no vehicle can get there. Lay a path on from here, or one that leads here.",
            "Truck Test World, B5",
            VehiclePathDesignRiskOrder.StopsVehicles,
            WhatTheTruckTestWorldShowed),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A vehicle path design risk kind without its row."),
    };
}
