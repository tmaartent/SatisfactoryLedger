using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Factories;

internal sealed class TracedFactory
{
    private readonly Lazy<bool> isTraceable;
    private readonly Lazy<FactoryMembers> members;
    private readonly Lazy<IReadOnlyDictionary<BuildableId, Guid>> owners;

    internal TracedFactory(
        StoredFactory factory,
        MachineMatch match,
        FactoryDefinition? definition,
        Lazy<WorldGraph> world,
        IReadOnlySet<ItemId> fluids,
        IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        Factory = factory;
        Machines = match.Ids;
        Missing = match.Missing;
        isTraceable = new Lazy<bool>(() => definition is not null && definition.IsTraceableIn(world.Value));
        members = new Lazy<FactoryMembers>(() => !isTraceable.Value
            ? throw new InvalidOperationException($"Factory {factory.Id} can't be traced in this snapshot.")
            : definition!.TraceMembers(world.Value, fluids));
        this.owners = new Lazy<IReadOnlyDictionary<BuildableId, Guid>>(() => OwnersAsSeenBy(factory.Id, members.Value, owners));
    }

    public StoredFactory Factory { get; }

    public IReadOnlyList<BuildableId> Machines { get; }

    public IReadOnlyList<StoredMachine> Missing { get; }

    public bool IsTraceable => isTraceable.Value;

    public FactoryMembers Members => members.Value;

    public IReadOnlyDictionary<BuildableId, Guid> Owners => owners.Value;

    private static Dictionary<BuildableId, Guid> OwnersAsSeenBy(Guid id, FactoryMembers members, IReadOnlyDictionary<BuildableId, Guid> owners)
    {
        Dictionary<BuildableId, Guid> seen = members.Machines.ToDictionary(machine => machine, _ => id);
        foreach ((BuildableId machine, Guid owner) in owners)
        {
            seen.TryAdd(machine, owner);
        }

        return seen;
    }
}
