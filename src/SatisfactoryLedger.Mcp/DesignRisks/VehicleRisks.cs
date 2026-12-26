using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class VehicleRisks(LedgerClient ledger, GameDataSource gameData) : IDesignRiskFamily
{
    private const string AboutTheWholeRoute = "noFuelOnTheRoute";

    public string Name => "vehicle";

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken)
    {
        GameData game = await gameData.GetAsync(cancellationToken);
        return (await ledger.GetVehiclesAsync(snapshotId, cancellationToken)).Map(vehicles => Of(vehicles, game));
    }

    private static string KeyOf(VehicleRiskResponse risk) => string.Join(
        '\n', [risk.Kind, risk.SitsAt, risk.From?.Node, risk.Stop?.Node, "vehicles", .. risk.Vehicles, "waits", .. risk.Waits.Select(wait => wait.Stop.Node)]);

    private static string NameOf(VehicleResponse vehicle) => string.IsNullOrWhiteSpace(vehicle.Name) ? "a vehicle without a name" : vehicle.Name;

    private static string NameOf(VehicleStopResponse stop) => stop.Name is null ? "a stop without a truck station" : Wording.Station(stop.Name);

    private static IEnumerable<DesignRiskNumber> FuelOf(FuelStopResponse stop, GameData game) =>
    [
        new($"{game.Item(stop.Fuel)} needed", stop.NeededPerMinute, "items/min"),
        new($"{game.Item(stop.Fuel)} its belts could bring", stop.CouldBringPerMinute, "items/min"),
    ];

    private FamilyRisks Of(VehiclesResponse vehicles, GameData game)
    {
        Dictionary<string, VehicleResponse> vehicleOf = vehicles.Vehicles.ToDictionary(vehicle => vehicle.Id);
        Dictionary<string, RiskKindResponse> kindOf = vehicles.VehicleRiskKinds.ToDictionary(kind => kind.Kind);
        return new FamilyRisks(
            vehicles.VehicleRiskKinds,
            vehicles.VehicleRisksNotCheckedBecause,
            [
                .. vehicles.Vehicles
                    .SelectMany(vehicle => vehicle.Risks)
                    .DistinctBy(KeyOf)
                    .Select(risk => AnswerOf(risk, kindOf[risk.Kind], ids => [.. ids.Select(id => vehicleOf[id])], game)),
            ]);
    }

    private DesignRiskAnswer AnswerOf(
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
            Name,
            kind,
            where,
            [.. vehicles.Select(vehicle => vehicle.Name), .. named.Select(stop => stop.Name).OfType<string>()],
            risk.Position,
            risk.FuelStop is { } fuelStop ? [.. risk.Numbers, .. FuelOf(fuelStop, game)] : risk.Numbers);

        static string StopNames(IEnumerable<VehicleStopResponse> all) => Wording.List([.. all.DistinctBy(stop => stop.Node).Select(NameOf)]);

        static string VehicleNames(IEnumerable<VehicleResponse> all) => Wording.Counted(all.Select(NameOf));
    }
}
