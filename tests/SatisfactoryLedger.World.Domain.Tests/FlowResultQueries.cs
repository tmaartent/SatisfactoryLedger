using SatisfactoryLedger.World.Domain.Flow;
using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Tests;

internal static class FlowResultQueries
{
    extension(FlowResult result)
    {
        public bool Settled => result.Parts.All(part => part.Settled);

        public int Sweeps => result.Parts.Count == 0 ? 0 : result.Parts.Max(part => part.Sweeps);

        public MachineState Machine(BuildableId id) => result.Machines.Single(machine => machine.Machine == id);

        public FlowPart PartOf(BuildableId id) => result.Parts.Single(part => part.Buildables.Contains(id));

        public double Flow(BuildableId from, BuildableId to, ItemId item) =>
            result.Connections.Where(connection => connection.From == from && connection.To == to).Sum(connection => connection.Items.GetValueOrDefault(item));
    }
}
