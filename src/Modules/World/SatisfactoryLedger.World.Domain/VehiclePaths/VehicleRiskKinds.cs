using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehicleRiskKinds
{
    private static readonly Uri WhatTheTruckTestWorldShowed = new("https://github.com/tmaartent/SatisfactoryLedger/issues/383");

    public static RiskKindRanking<VehicleRiskKind, VehicleRiskOrder> Ranking { get; } = new(Of);

    public static RiskKindRow<VehicleRiskOrder> Of(VehicleRiskKind kind) => kind switch
    {
        VehicleRiskKind.NotEnoughStations => new(
            "Not enough stations",
            "\"Too few stations\": the vehicle has fewer than two stops, so it has nowhere to drive to. Give it a second stop.",
            "The game's vehicle error (Truck Test World, E1)",
            VehicleRiskOrder.StopsTheVehicle,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.StationUnreachable => new(
            "Station unreachable",
            "\"Unable to reach station\": no way leads from the stop before to this stop over the vehicle paths that take this vehicle. Paths run one way, and the way back to the first stop counts too.",
            "The game's vehicle error (Truck Test World, E2, T3 and T4)",
            VehicleRiskOrder.StopsTheVehicle,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.IncompatibleStation => new(
            "Incompatible station",
            "A fluid truck at a solid truck station, or a solid vehicle at a fluid one: it docks and nothing is moved, and the game shows no error.",
            "Truck Test World, B7",
            VehicleRiskOrder.StopsTheVehicle,
            WhatTheTruckTestWorldShowed),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A vehicle risk kind without its row."),
    };
}
