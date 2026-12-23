using SatisfactoryLedger.World.Domain.Flow.Objects;

namespace SatisfactoryLedger.World.Domain.Flow;

internal sealed record PartResult(
    IReadOnlyList<Dictionary<ItemId, double>> Flows,
    IReadOnlyDictionary<BuildableId, MachineState> Machines,
    List<Bottleneck> Bottlenecks,
    List<UnusedSupply> Unused,
    List<UnknownSupply> Unknown,
    bool Settled,
    int Sweeps)
{
    public IReadOnlyDictionary<BuildableId, CouldBring> CouldBring { get; init; } =
        new Dictionary<BuildableId, CouldBring>();
}