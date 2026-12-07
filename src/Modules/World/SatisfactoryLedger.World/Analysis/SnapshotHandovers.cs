using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Tracing;
using SatisfactoryLedger.World.Factories;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Analysis;

internal static class SnapshotHandovers
{
    public static FactoryHandovers Of(SnapshotFactories factories, TracedFactory factory, FlowReadings readings) =>
        FactoryHandovers.Of(factories.World, readings, factory.Members, factory.Owners, factories.Sinks, factories.EndConsumers, factories.BuildingOf);

    public static Dictionary<Guid, string> NamesOf(StoredFactory factory, IEnumerable<StoredFactory> factories) =>
        factories.Prepend(factory).DistinctBy(other => other.Id).ToDictionary(other => other.Id, other => other.Name);
}
