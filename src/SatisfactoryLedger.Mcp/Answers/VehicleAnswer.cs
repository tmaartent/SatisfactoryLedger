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
        List<LegItCannotDrive> cannotDrive =
            [.. vehicle.Legs.Where(leg => leg.Problem is not null).Select(leg => LegItCannotDrive.Of(NameOf(leg.From), NameOf(leg.To), leg.Problem!))];
        return new VehicleAnswer(
            Wording.Vehicle(vehicle.Name),
            vehicle.Type,
            vehicle.Error,
            vehicle.Fuel is null ? null : game.Item(vehicle.Fuel),
            [.. vehicle.Stops.Where(stop => stop.Station is not null && vehicle.RefuelsAt.Contains(stop.Station)).DistinctBy(stop => stop.Station).Select(NameOf)],
            vehicle.RoundTripSeconds,
            [.. vehicle.Stops.Select(NameOf)],
            [.. vehicle.Legs.Where(leg => leg.LengthMetres is not null).Select(leg => new LegAnswer(NameOf(leg.From), NameOf(leg.To), leg.LengthMetres!.Value))],
            cannotDrive.Count == 0 ? null : cannotDrive,
            risks);
    }

    private static string NameOf(VehicleStopResponse stop) => Wording.TruckStop(stop.Name);
}
