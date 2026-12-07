namespace SatisfactoryLedger.World.Domain;

public sealed class FactoryMembers(
    IReadOnlySet<BuildableId> machines,
    IReadOnlySet<BuildableId> logistics,
    IReadOnlyList<FactoryConnection> outputs,
    IReadOnlyList<FactoryConnection> inputs,
    IReadOnlySet<BuildableId> suppliers,
    IReadOnlySet<BuildableId> producers)
{
    public IReadOnlySet<BuildableId> Machines { get; } = machines;

    public IReadOnlySet<BuildableId> Logistics { get; } = logistics;

    public IReadOnlyList<FactoryConnection> Outputs { get; } = outputs;

    public IReadOnlyList<FactoryConnection> Inputs { get; } = inputs;

    public IReadOnlySet<BuildableId> Suppliers { get; } = suppliers;

    public IReadOnlySet<BuildableId> Producers { get; } = producers;

    public bool Contains(BuildableId id) => Machines.Contains(id) || Logistics.Contains(id);
}
