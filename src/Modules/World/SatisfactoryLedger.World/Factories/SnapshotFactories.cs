using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Tracing;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Factories;

internal sealed class SnapshotFactories
{
    private readonly Lazy<WorldGraph> world;
    private readonly Lazy<HashSet<BuildableId>> sinks;
    private readonly Lazy<HashSet<BuildableId>> endConsumers;
    private readonly Lazy<Dictionary<BuildableId, string>> buildingOf;
    private readonly Dictionary<Guid, TracedFactory> byId;

    private SnapshotFactories(SnapshotDocument snapshot, Lazy<WorldGraph> world, List<TracedFactory> factories, Dictionary<BuildableId, Guid> owners)
    {
        this.world = world;
        sinks = new(() => IdsOf(snapshot, BuildableKind.Sink));
        endConsumers = new(() => IdsOf(snapshot, BuildableKind.EndConsumer));
        buildingOf = new(() => snapshot.Buildables.ToDictionary(buildable => BuildableId.Of(buildable.Id), buildable => buildable.ClassName));
        Factories = factories;
        Owners = owners;
        byId = [];
        foreach (TracedFactory factory in factories)
        {
            byId.TryAdd(factory.Factory.Id, factory);
        }
    }

    public WorldGraph World => world.Value;

    public IReadOnlySet<BuildableId> Sinks => sinks.Value;

    public IReadOnlySet<BuildableId> EndConsumers => endConsumers.Value;

    public IReadOnlyDictionary<BuildableId, string> BuildingOf => buildingOf.Value;

    public IReadOnlyList<TracedFactory> Factories { get; }

    public IReadOnlyDictionary<BuildableId, Guid> Owners { get; }

    public static SnapshotFactories Of(SnapshotDocument snapshot, IEnumerable<StoredFactory> factories)
    {
        Lazy<WorldGraph> world = new(snapshot.ToWorldGraph);
        HashSet<ItemId> fluids = [.. snapshot.Fluids.Select(ItemId.Of)];
        List<StoredFactory> stored = [.. factories];
        IReadOnlyList<MachineMatch> matches = MachineMatch.In(snapshot, stored);
        Dictionary<BuildableId, Guid> owners = [];
        foreach ((StoredFactory factory, MachineMatch match) in stored.Zip(matches).OrderBy(pair => pair.First, StoredFactory.OldestFirst))
        {
            foreach (BuildableId id in match.Ids)
            {
                owners.TryAdd(id, factory.Id);
            }
        }

        List<TracedFactory> traced = [];
        foreach ((StoredFactory factory, MachineMatch match) in stored.Zip(matches))
        {
            traced.Add(new TracedFactory(factory, match, factory.ToDefinition(match), world, fluids, owners));
        }

        return new SnapshotFactories(snapshot, world, traced, owners);
    }

    public TracedFactory? Find(Guid id) => byId.GetValueOrDefault(id);

    private static HashSet<BuildableId> IdsOf(SnapshotDocument snapshot, BuildableKind kind) =>
        [.. snapshot.Buildables.Where(buildable => buildable.BuildableKind == kind).Select(buildable => BuildableId.Of(buildable.Id))];
}
