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

    private const string RisksNotCheckedHelp = " risksNotChecked says which kinds of risk weren't checked in this snapshot, and why: not checked is not none.";

    [McpServerTool(Name = "find_trains", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The trains in a snapshot by name. Each with its locomotives, freight wagons and length, whether it's two-headed, its timetable stops " +
        "in order, each leg's length in metres, the legs it can't drive and why, and its train risks, also those where another train holds it up." +
        RisksNotCheckedHelp)]
    public async Task<Found<TrainAnswer>> FindTrainsAsync(
        [Description("The train's name as the game shows it, or part of it, e.g. \"Iron Express\"; empty for all of them, also those without a name.")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotChoice.IdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        RailsResponse rails = (await ledger.GetRailsAsync(snapshot.Id, cancellationToken)).OrThrow("trains");
        return NameSearch.Find(rails.Trains, train => train.Name, name, limit, "train", RisksNotChecked.Of(rails.TrainRiskKinds, rails.TrainRisksNotCheckedBecause))
            .Map(train => TrainAnswer.Of(train, DesignRiskFamilies.RisksOf(train, rails)));
    }

    [McpServerTool(Name = "find_vehicles", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The trucks, tractors and other vehicles in a snapshot by name. Each with its type, the error the game shows on it, its fuel and where " +
        "it refuels, its round trip in seconds, its stops in order, each leg's length in metres, the legs it can't drive and why, and its " +
        "vehicle risks, also those where another vehicle holds it up." +
        RisksNotCheckedHelp)]
    public async Task<Found<VehicleAnswer>> FindVehiclesAsync(
        [Description("The vehicle's name as the game shows it, or part of it, e.g. \"Coal Truck\"; empty for all of them, also those without a name.")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotChoice.IdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        GameData game = await gameData.GetAsync(cancellationToken);
        VehiclesResponse vehicles = (await ledger.GetVehiclesAsync(snapshot.Id, cancellationToken)).OrThrow("vehicles");
        return NameSearch.Find(vehicles.Vehicles, vehicle => vehicle.Name, name, limit, "vehicle", RisksNotChecked.Of(vehicles.VehicleRiskKinds, vehicles.VehicleRisksNotCheckedBecause))
            .Map(vehicle => VehicleAnswer.Of(vehicle, game, DesignRiskFamilies.RisksOf(vehicle, vehicles, game)));
    }

    [McpServerTool(Name = "find_drone_ports", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "The drone ports in a snapshot by name. Each with the port it's paired with and the flat distance to it in metres, how many drones are " +
        "based there, the home port of each drone flying in, the drones queueing there and for how many seconds, whether it can refuel drones, " +
        "and its drone risks with those of the drones using it. A pairing needn't be mutual." +
        RisksNotCheckedHelp)]
    public async Task<Found<DronePortAnswer>> FindDronePortsAsync(
        [Description("The port's name as the game shows it, or part of it, e.g. \"Coal Port\"; empty for all of them, also those without a name.")] string name,
        [Description(LimitHelp)] int limit = 5,
        [Description(SnapshotChoice.IdHelp)] string? snapshotId = null,
        CancellationToken cancellationToken = default)
    {
        SnapshotSummaryResponse snapshot = await snapshots.ChooseAsync(snapshotId, cancellationToken);
        DronesResponse drones = (await ledger.GetDronesAsync(snapshot.Id, cancellationToken)).OrThrow("drones");
        return NameSearch.Find(drones.Ports, port => port.Port.Name, name, limit, "drone port", RisksNotChecked.Of(drones.RiskKinds, drones.RisksNotCheckedBecause))
            .Map(port => DronePortAnswer.Of(port, drones, DesignRiskFamilies.RisksOf(port, drones)));
    }
}
