using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.Answers;

internal sealed record VehicleAnswer(
    string Name,
    string Type,
    string? Error,
    string? Fuel,
    IReadOnlyList<string> RefuelsAt,
    double? RoundTripSeconds,
    IReadOnlyList<string> Stops,
    IReadOnlyList<LegAnswer> Legs,
    IReadOnlyList<LegItCannotDrive>? CannotDrive,
    IReadOnlyList<DesignRiskAnswer> Risks)
{
    public static VehicleAnswer Of(VehicleResponse vehicle, GameData game, IReadOnlyList<DesignRiskAnswer> risks)
    {
        List<string> stops = [.. vehicle.Stops.Select(stop => Wording.TruckStop(stop.Name))];
        List<(string From, string To, VehicleLegResponse Leg)> legs =
            [.. vehicle.Legs.Select((leg, index) => (stops[index], stops[(index + 1) % stops.Count], leg))];
        List<LegItCannotDrive> cannotDrive =
            [.. legs.Where(leg => leg.Leg.Problem is not null).Select(leg => LegItCannotDrive.Of(leg.From, leg.To, leg.Leg.Problem!))];
        return new VehicleAnswer(
            Wording.Vehicle(vehicle.Name),
            vehicle.Type,
            vehicle.Error,
            vehicle.Fuel is null ? null : game.Item(vehicle.Fuel),
            [.. vehicle.Stops.Where(stop => stop.Station is not null && vehicle.RefuelsAt.Contains(stop.Station)).DistinctBy(stop => stop.Station).Select(stop => Wording.TruckStop(stop.Name))],
            vehicle.RoundTripSeconds,
            stops,
            [.. legs.Where(leg => leg.Leg.LengthMetres is not null).Select(leg => new LegAnswer(leg.From, leg.To, leg.Leg.LengthMetres!.Value))],
            cannotDrive.Count == 0 ? null : cannotDrive,
            risks);
    }
}
