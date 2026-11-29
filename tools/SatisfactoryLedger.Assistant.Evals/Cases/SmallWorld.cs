using SatisfactoryLedger.SharedKernel;
using SatisfactoryLedger.World.Contracts.Analysis;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.Assistant.Evals.Cases;

/// <summary>
/// A small world built in code for a predictable case, as <c>StockFindingsTests</c> builds one: what a save would say
/// (machines, belts and what they connect), stored with <see cref="EvalCatalog"/>; and its analysis set by hand, as
/// the solver would leave it, so the trace gives the case's cause and no other. A buildable's id is its name in the
/// case, not a save's <c>Persistent_Level:…</c> id: no player sees it, and the model isn't given ids.
/// </summary>
internal sealed class SmallWorld(string session)
{
    private readonly List<SavedBuildable> _buildables = [];
    private readonly List<Connection> _connections = [];
    private readonly List<MachineStateDocument> _machines = [];
    private readonly List<BottleneckDocument> _bottlenecks = [];
    private readonly List<UnusedSupplyDocument> _unused = [];
    private readonly Dictionary<string, Dictionary<string, double>> _into = new(StringComparer.Ordinal);

    public SmallWorld Machine(string name, string className, string? recipe, decimal clockPercent = 100) =>
        Add(new SavedMachine(BuildableId.Of(name), className, recipe, ClockSpeed.Percent(clockPercent), 1));

    public SmallWorld Miner(string name, string node) =>
        Add(new SavedProvider(BuildableId.Of(name), "Build_MinerMk1_C", node, ClockSpeed.Percent(100)));

    public SmallWorld Belt(string name, string className = "Build_ConveyorBeltMk1_C") =>
        Add(new SavedLogistics(BuildableId.Of(name), className, LogisticsKind.Belt));

    public SmallWorld Splitter(string name) =>
        Add(new SavedLogistics(BuildableId.Of(name), "Build_ConveyorAttachmentSplitter_C", LogisticsKind.Splitter));

    public SmallWorld Merger(string name) =>
        Add(new SavedLogistics(BuildableId.Of(name), "Build_ConveyorAttachmentMerger_C", LogisticsKind.Merger));

    /// <summary>A Storage Container holding what it holds at save time.</summary>
    public SmallWorld Container(string name, string item, decimal count) =>
        Add(new SavedLogistics(BuildableId.Of(name), "Build_StorageContainerMk1_C", LogisticsKind.StorageContainer)
        {
            Stock = new Dictionary<string, decimal>(StringComparer.Ordinal) { [item] = count },
        });

    /// <summary>A Drone Port with fuel in its slot and no drone of its own, nor any that refuels there.</summary>
    public SmallWorld DronePortWithoutDrones(string name, string fuel) =>
        Add(new SavedConsumer(BuildableId.Of(name), "Build_DroneStation_C") { Burns = new HashSet<string>(StringComparer.Ordinal) { fuel } });

    /// <summary>Connects each buildable to the next, in the direction items flow.</summary>
    public SmallWorld Line(params string[] names)
    {
        for (int i = 1; i < names.Length; i++)
        {
            _connections.Add(new Connection(BuildableId.Of(names[i - 1]), BuildableId.Of(names[i])));
        }

        return this;
    }

    public SmallWorld Running(string name) => State(new MachineStateDocument(name, 1, MachineLimit.None));

    /// <summary>A machine offered only <paramref name="share"/> of an input it needs.</summary>
    public SmallWorld Starved(string name, string item, double share) => State(new MachineStateDocument(
        name, share, MachineLimit.Starved, item, new Dictionary<string, double> { [item] = share }, new Dictionary<string, double>()));

    /// <summary>
    /// A machine short of more than one input: offered only its share of each. It runs at the smallest, and the item
    /// with that share is what limits it.
    /// </summary>
    public SmallWorld Starved(string name, params (string Item, double Share)[] inputs)
    {
        (string limiting, double share) = inputs.MinBy(input => input.Share);
        return State(new MachineStateDocument(
            name, share, MachineLimit.Starved, limiting, inputs.ToDictionary(input => input.Item, input => input.Share), new Dictionary<string, double>()));
    }

    /// <summary>A machine of which only <paramref name="share"/> of a product can leave.</summary>
    public SmallWorld Blocked(string name, string item, double share) => State(new MachineStateDocument(
        name, share, MachineLimit.OutputBlocked, item, new Dictionary<string, double>(), new Dictionary<string, double> { [item] = share }));

    /// <summary>What flows into a belt, splitter, merger or container, per minute.</summary>
    public SmallWorld Into(string name, string item, double perMinute)
    {
        (_into.TryGetValue(name, out Dictionary<string, double>? flows) ? flows : _into[name] = new(StringComparer.Ordinal))[item] = perMinute;
        return this;
    }

    /// <summary>A belt at its capacity while more is offered to it (BR-A12).</summary>
    public SmallWorld Bottleneck(string name, double capacity, double offeredMore)
    {
        _bottlenecks.Add(new BottleneckDocument(name, capacity, capacity, offeredMore));
        return this;
    }

    /// <summary>A provider that delivers less of an item than it offers (BR-A13).</summary>
    public SmallWorld Unused(string name, string item, double offered, double delivered)
    {
        _unused.Add(new UnusedSupplyDocument(name, item, offered, delivered));
        return this;
    }

    /// <summary>The world as the database stores it and reads it back.</summary>
    public CaseWorld Build()
    {
        var saved = new SavedWorld(new SaveInfo(session, 517554, new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc)), _buildables, _connections, []);
        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(saved, EvalCatalog.Catalog).ToJson());
        var analysis = new AnalysisDocument(
            AnalysisDocument.CurrentVersion,
            _machines,
            _bottlenecks,
            _unused,
            [],
            [],
            _into.ToDictionary(entry => entry.Key, entry => (IReadOnlyDictionary<string, double>)entry.Value, StringComparer.Ordinal));
        return new CaseWorld(snapshot, AnalysisDocument.FromJson(analysis.ToJson()));
    }

    private SmallWorld Add(SavedBuildable buildable)
    {
        _buildables.Add(buildable);
        return this;
    }

    private SmallWorld State(MachineStateDocument state)
    {
        _machines.Add(state);
        return this;
    }
}
