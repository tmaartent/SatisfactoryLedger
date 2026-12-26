using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class VehicleRisks(LedgerClient ledger, GameDataSource gameData) : IDesignRiskFamily
{
    private const string AboutTheWholeRoute = "noFuelOnTheRoute";

    private const string Family = "vehicle";

    public string Name => Family;

    public static FamilyRisks Of(VehiclesResponse vehicles, IEnumerable<VehicleRiskResponse> of, GameData game)
    {
        Dictionary<string, VehicleResponse> vehicleOf = vehicles.Vehicles.ToDictionary(vehicle => vehicle.Id);
        Dictionary<string, RiskKindResponse> kindOf = vehicles.VehicleRiskKinds.ToDictionary(kind => kind.Kind);
        return new FamilyRisks(
            vehicles.VehicleRiskKinds,
            vehicles.VehicleRisksNotCheckedBecause,
            [.. of.DistinctBy(KeyOf).Select(risk => AnswerOf(risk, kindOf[risk.Kind], ids => [.. ids.Select(id => vehicleOf[id])], game))]);
    }

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken)
    {
        GameData game = await gameData.GetAsync(cancellationToken);
        return (await ledger.GetVehiclesAsync(snapshotId, cancellationToken))
            .Map(vehicles => Of(vehicles, vehicles.Vehicles.SelectMany(vehicle => vehicle.Risks), game));
    }

    private static string KeyOf(VehicleRiskResponse risk) => string.Join(
        '\n', [risk.Kind, risk.SitsAt, risk.From?.Node, risk.Stop?.Node, "vehicles", .. risk.Vehicles, "waits", .. risk.Waits.Select(wait => wait.Stop.Node)]);

    private static string NameOf(VehicleStopResponse stop) => Wording.TruckStop(stop.Name);

    private static IEnumerable<DesignRiskNumber> FuelOf(FuelStopResponse stop, GameData game) =>
    [
        new($"{game.Item(stop.Fuel)} needed", stop.NeededPerMinute, "items/min"),
        new($"{game.Item(stop.Fuel)} its belts could bring", stop.CouldBringPerMinute, "items/min"),
    ];

    private static DesignRiskAnswer AnswerOf(
        VehicleRiskResponse risk, RiskKindResponse kind, Func<IReadOnlyList<string>, IReadOnlyList<VehicleResponse>> vehiclesOf, GameData game)
    {
        IReadOnlyList<VehicleResponse> vehicles = vehiclesOf(risk.Vehicles);
        IReadOnlyList<VehicleStopResponse> route = risk.Kind == AboutTheWholeRoute ? [.. vehicles.SelectMany(vehicle => vehicle.Stops)] : [];
        IReadOnlyList<VehicleStopResponse> waits = [.. risk.Waits.Select(wait => wait.Stop)];
        string stops = (risk.From, risk.Stop) switch
        {
            _ when route.Count > 0 => $", on its route along {StopNames(route)}",
            _ when waits.Count > 0 => $", waiting at {StopNames(waits)}",
            ({ } from, { } to) => $", between {NameOf(from)} and {NameOf(to)}",
            (null, { } at) => $", at {NameOf(at)}",
            _ => "",
        };
        string where = Wording.Sentence(VehicleNames(vehiclesOf(risk.Docking.Count > 0 ? risk.Docking : risk.Vehicles)))
            + stops
            + (risk.HeldUp.Count > 0 ? $", holding up {VehicleNames(vehiclesOf(risk.HeldUp))}" : "");
        IEnumerable<VehicleStopResponse> named = [.. new[] { risk.From, risk.Stop }.OfType<VehicleStopResponse>(), .. route, .. waits];
        return DesignRiskAnswer.Of(
            Family,
            kind,
            where,
            [.. vehicles.Select(vehicle => vehicle.Name), .. named.Select(stop => stop.Name).OfType<string>()],
            risk.Position,
            risk.FuelStop is { } fuelStop ? [.. risk.Numbers, .. FuelOf(fuelStop, game)] : risk.Numbers);

        static string StopNames(IEnumerable<VehicleStopResponse> all) => Wording.List([.. all.DistinctBy(stop => stop.Node).Select(NameOf)]);

        static string VehicleNames(IEnumerable<VehicleResponse> all) => Wording.Counted(all.Select(vehicle => Wording.Vehicle(vehicle.Name)));
    }
}
