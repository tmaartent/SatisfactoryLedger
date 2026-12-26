using System.ComponentModel;

using ModelContextProtocol.Server;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.DesignRisks;
using SatisfactoryLedger.Mcp.LedgerApi;
using SatisfactoryLedger.Mcp.Names;

namespace SatisfactoryLedger.Mcp.Tools;

[McpServerToolType]
internal sealed class LookupTools(LedgerClient ledger, SnapshotChoice snapshots, GameDataSource gameData)
{
    private const string LimitHelp = "How many to give at most; 5 when left out.";

    private const string SnapshotIdHelp = "The snapshot's id from list_snapshots; leave it out for the newest.";

    [McpServerTool(Name = "find_trains", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The trains in a snapshot by name. Each with its locomotives, freight wagons and length, whether it's two-headed, its timetable stops " +
        "in order, each leg's length in metres, the legs it can't drive and why, and its train risks, also those where another train holds it up.")]
    public async Task<Found<TrainAnswer>> FindTrainsAsync(
        [Description("The train's name as the game shows it, or part of it, e.g. \"Iron Express\".")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotIdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        RailsResponse rails = (await ledger.GetRailsAsync(snapshot.Id, cancellationToken)).OrThrow("trains");
        return NameSearch.Find(rails.Trains, train => train.Name, name, limit, "train", rails.TrainRisksNotCheckedBecause)
            .Map(train => TrainAnswer.Of(train, DesignRiskFamilies.RisksOf(train, rails)));
    }

    [McpServerTool(Name = "find_vehicles", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The trucks, tractors and other vehicles in a snapshot by name. Each with its type, the error the game shows on it, its fuel and where " +
        "it refuels, its round trip in seconds, its stops in order, each leg's length in metres, the legs it can't drive and why, and its " +
        "vehicle risks, also those where another vehicle holds it up.")]
    public async Task<Found<VehicleAnswer>> FindVehiclesAsync(
        [Description("The vehicle's name as the game shows it, or part of it, e.g. \"Coal Truck\"; empty for all of them, also those without a name.")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotIdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        GameData game = await gameData.GetAsync(cancellationToken);
        VehiclesResponse vehicles = (await ledger.GetVehiclesAsync(snapshot.Id, cancellationToken)).OrThrow("vehicles");
        return NameSearch.Find(vehicles.Vehicles, vehicle => vehicle.Name, name, limit, "vehicle", vehicles.VehicleRisksNotCheckedBecause)
            .Map(vehicle => VehicleAnswer.Of(vehicle, game, DesignRiskFamilies.RisksOf(vehicle, vehicles, game)));
    }
}
