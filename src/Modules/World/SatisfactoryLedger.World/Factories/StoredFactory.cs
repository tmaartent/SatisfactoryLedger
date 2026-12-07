using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.Factories;

internal sealed class StoredFactory
{
    public static IComparer<StoredFactory> OldestFirst { get; } = Comparer<StoredFactory>.Create((one, other) => one.Id.CompareTo(other.Id));

    public required Guid Id { get; init; }

    public required string World { get; init; }

    public required string Name { get; set; }

    public List<StoredMachine> Machines { get; set; } = [];

    public FactoryDefinition? ToDefinition(MachineMatch match) => Machines.Count == 0 ? null : new(match.Ids);
}
