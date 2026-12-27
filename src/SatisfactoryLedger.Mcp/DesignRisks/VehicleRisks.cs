using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class VehicleRisks(LedgerClient ledger, GameDataSource gameData) : IDesignRiskFamily
{
    private const string Family = "vehicle";

    public string Name => Family;

    public static FamilyRisks Of(VehiclesResponse vehicles, IEnumerable<int> of, GameData game)
    {
        Dictionary<string, VehicleResponse> vehicleOf = vehicles.Vehicles.ToDictionary(vehicle => vehicle.Id);
        return FamilyRisks.Of(
            vehicles.VehicleRiskKinds,
            vehicles.VehicleRisksNotCheckedBecause,
            of.Order(),
            index => vehicles.VehicleRisks[index].Kind,
            (index, kind) => AnswerOf(vehicles.VehicleRisks[index], kind, ids => [.. ids.Select(id => vehicleOf[id])], game));
    }

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken)
    {
        GameData game = await gameData.GetAsync(cancellationToken);
        return (await ledger.GetVehiclesAsync(snapshotId, cancellationToken))
            .Map(vehicles => Of(vehicles, Enumerable.Range(0, vehicles.VehicleRisks.Count), game));
    }

    private static string NameOf(VehicleStopResponse stop) => Wording.TruckStop(stop.Name);

    private static DesignRiskAnswer AnswerOf(
        VehicleRiskResponse risk, RiskKindResponse kind, Func<IReadOnlyList<string>, IReadOnlyList<VehicleResponse>> vehiclesOf, GameData game)
    {
        IReadOnlyList<VehicleResponse> vehicles = vehiclesOf(risk.Vehicles);
        IReadOnlyList<VehicleStopResponse> waits = [.. risk.Waits.Select(wait => wait.Stop)];
        string stops = (risk.From, risk.Stop) switch
        {
            _ when risk.RouteStops.Count > 0 => $", on its route along {StopNames(risk.RouteStops)}",
            _ when waits.Count > 0 => $", waiting at {StopNames(waits)}",
            ({ } from, { } to) => $", between {NameOf(from)} and {NameOf(to)}",
            (null, { } at) when risk.FuelStop is { } fuelStop => $", refuelling with {game.Item(fuelStop.Fuel)} at {NameOf(at)}",
            (null, { } at) => $", at {NameOf(at)}",
            _ => "",
        };
        string where = Wording.Sentence(VehicleNames(vehiclesOf(risk.Docking.Count > 0 ? risk.Docking : risk.Vehicles)))
            + stops
            + (risk.HeldUp.Count > 0 ? $", holding up {VehicleNames(vehiclesOf(risk.HeldUp))}" : "");
        IEnumerable<VehicleStopResponse> named = [.. new[] { risk.From, risk.Stop }.OfType<VehicleStopResponse>(), .. risk.RouteStops, .. waits];
        return DesignRiskAnswer.Of(
            Family,
            kind,
            where,
            [.. vehicles.Select(vehicle => Wording.Vehicle(vehicle.Name)), .. named.Select(stop => stop.Name).OfType<string>().Select(Wording.Station)],
            risk.Position,
            risk.Numbers);

        static string StopNames(IEnumerable<VehicleStopResponse> all) => Wording.List([.. all.DistinctBy(stop => stop.Node).Select(NameOf)]);

        static string VehicleNames(IEnumerable<VehicleResponse> all) => Wording.Counted(all.Select(vehicle => Wording.Vehicle(vehicle.Name)));
    }
}
