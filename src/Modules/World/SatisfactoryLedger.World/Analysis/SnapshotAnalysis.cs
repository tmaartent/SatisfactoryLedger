using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Tracing;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Factories;
using SatisfactoryLedger.World.Snapshots;
namespace SatisfactoryLedger.World.Analysis;

internal static class SnapshotAnalysis
{
    private const int MeaningfulDecimals = 4;

    public static AnalysisResponse For(SnapshotDocument snapshot, AnalysisDocument analysis)
    {
        WorldGraph world = snapshot.ToWorldGraph();
        return Findings(snapshot, world, AnalysisReadings.Of(world, analysis), analysis, analysis.UnsettledParts, _ => true, _ => true, _ => true, wholeWorld: true);
    }

    public static FactoryAnalysisResponse? ForFactory(
        SnapshotDocument snapshot, StoredFactory factory, AnalysisDocument analysis, IReadOnlyList<StoredFactory> factories)
    {
        var inSnapshot = SnapshotFactories.Of(snapshot, factories);
        TracedFactory traced = inSnapshot.Find(factory.Id)!;
        if (!traced.IsTraceable)
        {
            return null;
        }

        WorldGraph world = inSnapshot.World;
        FlowReadings readings = AnalysisReadings.Of(world, analysis);
        FactoryMembers members = traced.Members;
        bool IsMember(string id) => members.Contains(BuildableId.Of(id));
        List<UnsettledPartDocument> parts = [.. analysis.UnsettledParts.Where(part => part.Buildables.Any(IsMember))];
        AnalysisResponse findings = Findings(
            snapshot,
            world,
            readings,
            analysis,
            parts,
            id => members.Machines.Contains(BuildableId.Of(id)),
            id => members.Logistics.Contains(BuildableId.Of(id)),
            id => members.Suppliers.Contains(BuildableId.Of(id)),
            wholeWorld: false);
        FactoryHandovers handovers = SnapshotHandovers.Of(inSnapshot, traced, readings);
        Dictionary<Guid, string> names = SnapshotHandovers.NamesOf(factory, factories);

        return new FactoryAnalysisResponse(
            factory.Id,
            factory.Name,
            findings.Settled,
            findings.Summary,
            findings.GeneratorSummary,
            FactoryOutputs.Of(handovers, names),
            FactoryInputs.Of(handovers, names),
            PowerOf(snapshot, members, readings),
            findings.Machines,
            findings.Generators,
            findings.Bottlenecks,
            findings.UnusedSupply,
            findings.UnknownSupply);
    }

    internal static FactoryPower? PowerOf(SnapshotDocument snapshot, FactoryMembers members, FlowReadings readings)
    {
        Dictionary<string, GeneratorDocument> catalog = (snapshot.Generators ?? []).ToDictionary(generator => generator.Id, StringComparer.Ordinal);
        List<(double AtFullSpeed, double Utilisation)> generators = [.. snapshot.Buildables
            .Where(buildable => members.Machines.Contains(BuildableId.Of(buildable.Id)) && buildable.Role == BuildableDocumentRole.Consumer)
            .Where(buildable => catalog.ContainsKey(buildable.ClassName))
            .Select(buildable => (
                (double)(catalog[buildable.ClassName].PowerMegawatts * (buildable.ClockPercent ?? 100) / 100),
                readings.Machine(BuildableId.Of(buildable.Id))?.Utilisation ?? 0))];
        return generators.Count == 0
            ? null
            : new FactoryPower(
                Round(generators.Sum(generator => generator.AtFullSpeed * generator.Utilisation)),
                Round(generators.Sum(generator => generator.AtFullSpeed)));
    }

    private static AnalysisResponse Findings(
        SnapshotDocument snapshot,
        WorldGraph world,
        FlowReadings readings,
        AnalysisDocument analysis,
        IReadOnlyCollection<UnsettledPartDocument> unsettled,
        Func<string, bool> isMachine,
        Func<string, bool> isConduit,
        Func<string, bool> isSupplier,
        bool wholeWorld)
    {
        Dictionary<string, BuildableDocument> buildables = snapshot.Buildables.ToDictionary(buildable => buildable.Id, StringComparer.Ordinal);
        HashSet<string> approximate = analysis.Approximate();
        HashSet<string> truckStations = [.. (snapshot.VehiclePaths?.Stations ?? []).Select(station => station.Id)];
        (string? Item, double? Minutes) Stock(MachineStateDocument state) => OnStock(world, readings, state);

        List<MachineStateDocument> machines = [.. analysis.Machines
            .Where(machine => buildables[machine.Id].Role == BuildableDocumentRole.Machine && isMachine(machine.Id))];
        List<MachineStateDocument> generators = [.. analysis.Machines
            .Where(machine => buildables[machine.Id].Role == BuildableDocumentRole.Consumer && buildables[machine.Id].Fuel is not null && isMachine(machine.Id))];
        int fuelUnknown = snapshot.Buildables.Count(buildable =>
            buildable.IsGenerator && buildable.Fuel is null && isMachine(buildable.Id));
        return new AnalysisResponse(
            unsettled.Count == 0,
            new AnalysisSummary(
                machines.Count,
                machines.Count(machine => machine.Limit == MachineLimit.None),
                machines.Count(machine => machine.Limit == MachineLimit.Starved),
                machines.Count(machine => machine.Limit == MachineLimit.OutputBlocked),
                machines.Count(machine => machine.Limit == MachineLimit.NoRecipe)),
            new GeneratorSummary(
                generators.Count + fuelUnknown,
                generators.Count(generator => generator.Limit == MachineLimit.None),
                generators.Count(generator => generator.Limit == MachineLimit.Starved),
                generators.Count(generator => generator.Limit == MachineLimit.OutputBlocked),
                fuelUnknown),
            [
                .. unsettled.OrderByDescending(part => part.Buildables.Count)
                    .Select(part => new ApproximatePart(part.Buildables.Count, part.Sweeps, part.Buildables[0]))
            ],
            [
                .. machines
                    .OrderBy(machine => machine.Utilisation).ThenBy(machine => machine.Id, StringComparer.Ordinal)
                    .Select(machine => new MachineFinding(
                        machine.Id,
                        buildables[machine.Id].ClassName,
                        buildables[machine.Id].Recipe,
                        Round(machine.Utilisation),
                        machine.Limit,
                        machine.LimitingItem,
                        buildables[machine.Id].Position,
                        approximate.Contains(machine.Id),
                        Shares(machine.StarvedOf),
                        Shares(machine.BlockedOn),
                        Stock(machine).Item,
                        Stock(machine).Minutes))
            ],
            [
                .. analysis.Bottlenecks.Where(bottleneck => isConduit(bottleneck.Id))
                    .OrderByDescending(bottleneck => bottleneck.OfferedMore).ThenBy(bottleneck => bottleneck.Id, StringComparer.Ordinal)
                    .Select(bottleneck => new BottleneckFinding(
                        bottleneck.Id,
                        buildables[bottleneck.Id].ClassName,
                        Round(bottleneck.Capacity),
                        Round(bottleneck.Flow),
                        Round(bottleneck.OfferedMore),
                        buildables[bottleneck.Id].Position,
                        approximate.Contains(bottleneck.Id)))
            ],
            [
                .. analysis.UnusedSupply.Where(supply => isSupplier(supply.Id))
                    .OrderByDescending(supply => supply.Offered - supply.Delivered).ThenBy(supply => supply.Id, StringComparer.Ordinal)
                    .Select(supply => new UnusedSupplyFinding(
                        supply.Id,
                        buildables[supply.Id].ClassName,
                        supply.Item,
                        Round(supply.Offered),
                        Round(supply.Delivered),
                        buildables[supply.Id].Position,
                        approximate.Contains(supply.Id)))
            ],
            [
                .. analysis.UnknownSupply.Where(supply => isSupplier(supply.Id))
                    .OrderBy(supply => supply.Confirmed).ThenBy(supply => supply.StockMinutes ?? -1).ThenBy(supply => supply.Id, StringComparer.Ordinal)
                    .Select(supply => new UnknownSupplyFinding(
                        supply.Id,
                        buildables[supply.Id].ClassName,
                        supply.Delivered.OrderBy(entry => entry.Key, StringComparer.Ordinal).ToDictionary(entry => entry.Key, entry => Round(entry.Value)),
                        supply.StockMinutes is { } minutes ? Round(minutes) : null,
                        supply.Confirmed,
                        buildables[supply.Id].Position,
                        approximate.Contains(supply.Id)))
            ],
            [
                .. generators
                    .OrderBy(generator => generator.Utilisation).ThenBy(generator => generator.Id, StringComparer.Ordinal)
                    .Select(generator => new GeneratorFinding(
                        generator.Id,
                        buildables[generator.Id].ClassName,
                        buildables[generator.Id].Fuel!,
                        Round(generator.Utilisation),
                        generator.Limit,
                        generator.LimitingItem,
                        buildables[generator.Id].Position,
                        approximate.Contains(generator.Id),
                        Shares(generator.StarvedOf),
                        Shares(generator.BlockedOn),
                        Stock(generator).Item,
                        Stock(generator).Minutes))
            ],
            wholeWorld ? [.. Refuelled(world, readings, truckStations, false).Select(port => new DronePortFinding(
                port.Id, buildables[port.Id].ClassName, port.Fuel, port.Burns, port.Supplied, buildables[port.Id].Position, approximate.Contains(port.Id), NoDroneRefuels: port.Burns is null))] : [],
            wholeWorld ? PipeFlows.Of(snapshot, readings) : [],
            wholeWorld ? [.. Refuelled(world, readings, truckStations, true).Select(station => new TruckStationFinding(
                station.Id, buildables[station.Id].ClassName, station.Fuel, station.Burns, station.Supplied, buildables[station.Id].Position, approximate.Contains(station.Id), NoVehicleRefuels: station.Burns is null))] : []);
    }

    private static (string? Item, double? Minutes) OnStock(WorldGraph world, FlowReadings readings, MachineStateDocument state)
    {
        (string? Item, double? Minutes) first = (null, null);
        if (world.Find(BuildableId.Of(state.Id)) is not { } running)
        {
            return first;
        }

        IReadOnlyDictionary<ItemId, decimal> stock = running.InputStock;
        foreach ((ItemId item, SharedKernel.Rate rate) in running.Demand)
        {
            double perMinute = rate.ToDouble();
            if (!stock.TryGetValue(item, out decimal held) || perMinute <= 0 || (double)held < perMinute * SteadyState.ConfirmedMinutes)
            {
                continue;
            }

            double shortfall = perMinute * state.Utilisation - readings.Reaching(BuildableId.Of(state.Id), item);
            if (shortfall > SteadyState.Tolerance && (first.Minutes is null || (double)held / shortfall < first.Minutes))
            {
                first = (item.Id, Round((double)held / shortfall));
            }
        }

        return first;
    }

    private static IEnumerable<(string Id, string Fuel, double? Burns, double Supplied)> Refuelled(WorldGraph world, FlowReadings readings, HashSet<string> truckStations, bool atTruckStations)
    {
        List<(string Id, string Fuel, double? Burns)> stations = [];
        foreach (Buildable buildable in world.Buildables.Where(buildable => truckStations.Contains(buildable.Id.Id) == atTruckStations))
        {
            (IReadOnlySet<ItemId> burns, FuelBurn? burn) = buildable switch
            {
                Provider provider => (provider.Burns, provider.FuelBurn),
                Consumer consumer => (consumer.Burns, consumer.FuelBurn),
                _ => (new HashSet<ItemId>(), null),
            };
            switch (burn)
            {
                case FuelBurn.Known known:
                    stations.Add((buildable.Id.Id, burns.First().Id, known.PerMinute.ToDouble()));
                    break;
                case FuelBurn.NoOneRefuels:
                    stations.Add((buildable.Id.Id, burns.First().Id, null));
                    break;
            }
        }

        return stations
            .Select(station => (station.Id, station.Fuel, station.Burns, Supplied: readings.Reaching(BuildableId.Of(station.Id), ItemId.Of(station.Fuel))))
            .OrderBy(station => station.Burns is null).ThenBy(station => station.Burns is 0).ThenBy(station => station.Burns is > 0 and var burns ? station.Supplied / burns : 0)
            .ThenBy(station => station.Id, StringComparer.Ordinal)
            .Select(station => (station.Id, station.Fuel, station.Burns is { } burns ? Round(burns) : (double?)null, Round(station.Supplied)));
    }

    private static Dictionary<string, double> Shares(IReadOnlyDictionary<string, double>? shares)
    {
        Dictionary<string, double> ordered = new(StringComparer.Ordinal);
        foreach ((string item, double share) in (shares ?? new Dictionary<string, double>()).OrderBy(entry => entry.Value).ThenBy(entry => entry.Key, StringComparer.Ordinal))
        {
            ordered[item] = Round(share);
        }

        return ordered;
    }

    internal static double Round(double value) => Math.Round(value, MeaningfulDecimals, MidpointRounding.AwayFromZero);

    internal static IEnumerable<(T Value, double PerMinute)> Shown<T>(IEnumerable<T> values, Func<T, double> perMinute) =>
        values.Select(value => (Value: value, PerMinute: Round(perMinute(value)))).Where(shown => shown.PerMinute > 0);
}