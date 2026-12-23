using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Tests;

internal sealed class TestFlow
{
    private readonly List<FlowNode> _nodes = [];
    private readonly List<Connection> _connections = [];
    private readonly HashSet<ItemId> _fluids = [];

    public static BuildableId Id(string name) => BuildableId.Of(name);

    public TestFlow Provider(string id, ItemId item, double offer) => Add(new FlowProvider(Id(id), item, offer));

    public TestFlow UnknownSource(string id, params (ItemId Item, double Count)[] stock) =>
        Add(new FlowUnknownSource(Id(id), stock.ToDictionary(entry => entry.Item, entry => entry.Count)));

    public TestFlow EmptyStation(string id, params ItemId[] cargo) =>
        Add(new FlowUnknownSource(Id(id), new Dictionary<ItemId, double>(), Cargo: cargo.ToHashSet()));

    public TestFlow Machine(string id, (ItemId Item, double Rate)[] demand, (ItemId Item, double Rate)[] production) =>
        Add(new FlowMachine(Id(id), demand.ToDictionary(e => e.Item, e => e.Rate), production.ToDictionary(e => e.Item, e => e.Rate)));

    public TestFlow MachineOnStock(string id, (ItemId Item, double Rate)[] demand, (ItemId Item, double Rate)[] production, params ItemId[] stocked) =>
        Add(new FlowMachine(Id(id), demand.ToDictionary(e => e.Item, e => e.Rate), production.ToDictionary(e => e.Item, e => e.Rate), stocked.ToHashSet()));

    public TestFlow MachineLeaving(string id, ItemId input, double asks, ItemId output, double makes) =>
        Add(new FlowMachine(Id(id), new Dictionary<ItemId, double> { [input] = asks }, new Dictionary<ItemId, double> { [output] = makes },
            Leaving: new HashSet<ItemId> { output }));

    public TestFlow Machine(string id, ItemId input, double asks, ItemId output, double makes) =>
        Machine(id, [(input, asks)], [(output, makes)]);

    public TestFlow Fluid(ItemId item)
    {
        _fluids.Add(item);
        return this;
    }

    public TestFlow Belt(string id, double capacity = 1200) => Add(new FlowConduit(Id(id), capacity, Carries.Solids));

    public TestFlow Pipe(string id, double capacity = 600) => Add(new FlowConduit(Id(id), capacity, Carries.Fluids));

    public TestFlow PipeNetwork(string id) => Add(new FlowSplitter(Id(id), Carries.Fluids));

    public TestFlow Splitter(string id) => Add(new FlowSplitter(Id(id), Carries.Solids));

    public TestFlow SmartSplitter(string id, params SortRule[] rules) => Add(new FlowSplitter(Id(id), Carries.Solids, rules));

    public TestFlow Merger(string id) => Add(new FlowMerger(Id(id), Carries.Solids));

    public TestFlow PriorityMerger(string id, params int[] priorities) => Add(new FlowMerger(Id(id), Carries.Solids, priorities));

    public TestFlow Sink(string id) => Add(new FlowSink(Id(id)));

    public TestFlow Inventory(string id, Inventory inventory, bool leftoversOnly = false) =>
        Add(new FlowSink(Id(id), LeftoversOnly: leftoversOnly, Inventory: inventory));

    public TestFlow Uploader(string id) => Add(new FlowSink(Id(id), LeftoversOnly: true));

    public TestFlow StationBurning(string id, params ItemId[] fuels) =>
        Add(new FlowUnknownSource(Id(id), new Dictionary<ItemId, double>(), Carries.Anything, fuels.ToHashSet()));

    public TestFlow StationBurning(string id, ItemId fuel, double perMinute) =>
        Add(new FlowUnknownSource(Id(id), new Dictionary<ItemId, double>(), Carries.Anything, new HashSet<ItemId> { fuel }, perMinute));

    public TestFlow LoadingStationBurning(string id, ItemId fuel, double perMinute) =>
        Add(new FlowSink(Id(id), new HashSet<ItemId> { fuel }, BurnRate: perMinute));

    public TestFlow LoadingStationBurning(string id, params ItemId[] fuels) => Add(new FlowSink(Id(id), fuels.ToHashSet()));

    public TestFlow TruckStation(string id, string fuelBelt, ItemId? fuel = null, double? burnReading = null) =>
        Add(new FlowSink(Id(id), fuel is null ? null : new HashSet<ItemId> { fuel }, BurnRate: burnReading) { FuelBelt = Id(fuelBelt) });

    public TestFlow Connect(params string[] chain)
    {
        for (int i = 1; i < chain.Length; i++)
        {
            _connections.Add(new Connection(Id(chain[i - 1]), Id(chain[i])));
        }

        return this;
    }

    public TestFlow ConnectPort(string from, int port, string to)
    {
        _connections.Add(new Connection(Id(from), Id(to), FromPort: port));
        return this;
    }

    public TestFlow ConnectInto(string from, string to, int port)
    {
        _connections.Add(new Connection(Id(from), Id(to), ToPort: port));
        return this;
    }

    public FlowResult Run(int maxSweeps = SteadyState.MaxSweeps) => SteadyState.Of(Network(), maxSweeps);

    public FlowNetwork Network() => new(_nodes, _connections, _fluids);

    private TestFlow Add(FlowNode node)
    {
        _nodes.Add(node);
        return this;
    }
}
