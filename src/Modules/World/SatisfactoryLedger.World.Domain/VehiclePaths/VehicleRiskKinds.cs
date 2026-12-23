using SatisfactoryLedger.World.Domain.Flow.Objects;
using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public static class VehicleRiskKinds
{
    private static readonly Uri WhatTheTruckTestWorldShowed = new("https://github.com/tmaartent/SatisfactoryLedger/issues/383");

    public static string NotCheckedWithoutPathBlocks => "The snapshot doesn't hold the blocks of its vehicle paths: import the save again to check this.";

    public static RiskKindRanking<VehicleRiskKind, VehicleRiskOrder> Ranking { get; } = new(Of);

    public static string SkippedLegacyPaths(int count) => count == 1
        ? "1 legacy path on the vehicles' routes was skipped: the game doesn't work out its intersections."
        : $"{count} legacy paths on the vehicles' routes were skipped: the game doesn't work out their intersections.";

    public static string NotCheckedWithoutTheFuelAtItsStops(int count) => count == 1
        ? "1 vehicle was skipped: the snapshot doesn't hold the fuel at one of its stops. Import the save again to check it."
        : $"{count} vehicles were skipped: the snapshot doesn't hold the fuel at one of their stops. Import the save again to check them.";

    public static string NotCheckedWhileTheFlowIsWorkedOut => "Not checked: the flow analysis is still being worked out.";

    public static string NotCheckedWithoutTheFlow(string error) => $"Not checked: the flow analysis failed. {error}";

    public static string? NotCheckedWithoutTheNeedAt(IEnumerable<FuelNeed> needs) =>
        NotCheckedAt(needs.OfType<FuelNeed.NotKnown>().Select(need => (need.Station.Name, need.Why)), WhyTheNeedIsUnknown);

    public static string? NotCheckedWithoutAReliableFigureAt(IEnumerable<(string Station, CouldBringUnreliable Why)> stations) =>
        NotCheckedAt(stations, WhyTheFigureIsUnreliable);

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
        VehicleRiskKind.NoFuelOnTheRoute => new(
            "No fuel on the route",
            "\"Out of fuel\": none of the vehicle's stops can refuel it. No truck station there has fuel in its slot or a belt bringing fuel, so it drives until its tank is empty.",
            "The game's vehicle error (Truck Test World, E1)",
            VehicleRiskOrder.StopsTheVehicle,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.IncompatibleStation => new(
            "Incompatible station",
            "A fluid truck at a solid truck station, or a solid vehicle at a fluid one: it docks and nothing is moved, and the game shows no error.",
            "Truck Test World, B7",
            VehicleRiskOrder.StopsTheVehicle,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.FuelStopCantKeepUp => new(
            "Fuel stop can't keep up",
            "The vehicles that refuel at this truck station need more fuel a minute than its belts could bring, so its fuel slot runs empty and in the end they do too. A vehicle's need is split evenly over the stops that can refuel it.",
            "Truck Test World, F1: 5 MJ for each metre of a route's virtual length",
            VehicleRiskOrder.StopsLaterOrCanLock,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.WaitCycleAtIntersections => new(
            "Wait cycle at intersections",
            "\"Vehicle has spent too long waiting for a junction\": vehicles stand at stops that lie in an intersection, and each needs the intersection the next one stands in, back to the first. Once they all stand there, none can leave.",
            "The game's vehicle error (Truck Test World, B1)",
            VehicleRiskOrder.StopsLaterOrCanLock,
            WhatTheTruckTestWorldShowed),
        VehicleRiskKind.StationOnThroughPath => new(
            "Station on a through path",
            "Other vehicles drive over this truck station's docking node without stopping: they wait behind each vehicle that docks there, 10 s a dock.",
            "Truck Test World, B3",
            VehicleRiskOrder.Delays,
            WhatTheTruckTestWorldShowed),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A vehicle risk kind without its row."),
    };

    private static string? NotCheckedAt<TWhy>(IEnumerable<(string Station, TWhy Why)> stations, Func<TWhy, string> textOf)
    {
        string[] reasons =
        [
            .. stations
                .GroupBy(station => station.Why, station => station.Station)
                .OrderBy(alike => alike.Key)
                .Select(alike => $"Not checked at {NamesOf([.. alike])}: {textOf(alike.Key)}"),
        ];
        return reasons.Length > 0 ? string.Join('\n', reasons) : null;
    }

    private static string WhyTheNeedIsUnknown(FuelNeedUnknown why) => why switch
    {
        FuelNeedUnknown.NoStationFuel => "the snapshot doesn't hold the fuel at one of the stops of a vehicle that stops there. Import the save again to check it.",
        FuelNeedUnknown.NoTwoDocks => "a vehicle that stops there hasn't docked twice at any of its stops yet, so its round trip isn't known.",
        FuelNeedUnknown.NoPredictedRoute => "a vehicle that stops there has a leg that can't be predicted.",
        FuelNeedUnknown.NoFuelEnergy => "the snapshot doesn't hold the energy of the fuel of a vehicle that stops there. Import the game file and then the save again to check it.",
        FuelNeedUnknown.DifferentFuels => "its fuel slot and the vehicles that stop there don't all hold the same fuel.",
        _ => throw new ArgumentOutOfRangeException(nameof(why), why, "A reason without its text."),
    };

    private static string WhyTheFigureIsUnreliable(CouldBringUnreliable why) => why switch
    {
        CouldBringUnreliable.UnknownBeltSpeed => "its fuel comes only over belts whose speed isn't known, so they could bring more than was worked out.",
        CouldBringUnreliable.MixedItems => "a plain splitter on the way of its fuel carries mixed items, so its belts could bring more than was worked out.",
        CouldBringUnreliable.NotSettled => "the flow analysis didn't settle on the line that brings its fuel, so what its belts could bring is only approximate.",
        _ => throw new ArgumentOutOfRangeException(nameof(why), why, "A reason without its text."),
    };

    private static string NamesOf(string[] stations)
    {
        int nameless = stations.Count(string.IsNullOrWhiteSpace);
        string[] unnamed = nameless switch
        {
            0 => [],
            1 => ["a truck station without a name"],
            _ => [$"{nameless} truck stations without a name"],
        };
        return string.Join(", ", stations.Where(name => !string.IsNullOrWhiteSpace(name)).Order(StringComparer.Ordinal).Concat(unnamed));
    }
}
