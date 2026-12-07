using MachineBuilding = SatisfactoryLedger.World.Domain.Machine;

namespace SatisfactoryLedger.World.Domain.Tracing;

public sealed class FlowReadings(
    WorldGraph world,
    IReadOnlyDictionary<BuildableId, MachineReading> machines,
    IReadOnlyDictionary<BuildableId, double> offeredMoreAtBottlenecks,
    IReadOnlyDictionary<BuildableId, IReadOnlyDictionary<ItemId, double>> spareByProvider,
    IReadOnlyDictionary<BuildableId, IReadOnlyDictionary<ItemId, double>> deliveredByUnknownSupply,
    IReadOnlyDictionary<BuildableId, IReadOnlyDictionary<ItemId, double>> flowingInto)
{
    private static readonly IReadOnlyDictionary<ItemId, double> Nothing = new Dictionary<ItemId, double>();

    public MachineReading? Machine(BuildableId id) => machines.GetValueOrDefault(id);

    public bool IsBottleneck(BuildableId id) => offeredMoreAtBottlenecks.ContainsKey(id);

    public double OfferedMore(BuildableId id) => offeredMoreAtBottlenecks.GetValueOrDefault(id);

    public double Spare(BuildableId id, ItemId item) => spareByProvider.GetValueOrDefault(id)?.GetValueOrDefault(item) ?? 0;

    public bool IsUnknownSupply(BuildableId id) => deliveredByUnknownSupply.ContainsKey(id);

    public double Delivered(BuildableId id, ItemId item) => deliveredByUnknownSupply.GetValueOrDefault(id)?.GetValueOrDefault(item) ?? 0;

    public double Carries(BuildableId id, ItemId item) => Carrying(id).GetValueOrDefault(item);

    public IReadOnlyDictionary<ItemId, double> Carrying(BuildableId id) => Carrying(id, []);

    public double Room(BuildableId id) => world.Find(id) is Logistics { Capacity: { } capacity }
        ? capacity.ToDouble() - Carrying(id).Values.Sum()
        : double.PositiveInfinity;

    public double Takes(BuildableId id, ItemId item) =>
        (Machine(id)?.Utilisation ?? 0) * (world.Find(id)?.DemandOf(item).ToDouble() ?? 0);

    public double Reaching(BuildableId id, ItemId item)
    {
        List<Logistics> lines = [.. world.Upstream(id).OfType<Logistics>()];
        bool shared = world.Find(id) is MachineBuilding or Consumer { BurnsKnownFuel: true }
            && lines.Exists(line => line.Kind is LogisticsKind.PipeNetwork or LogisticsKind.PipeJunction && world.Downstream(line.Id).Skip(1).Any());
        return shared ? Takes(id, item) : lines.Sum(line => Carries(line.Id, item));
    }

    public double Into(BuildableId id, ItemId item) => world.Find(id) switch
    {
        Logistics => Carries(id, item),
        MachineBuilding or Consumer { BurnsKnownFuel: true } => Takes(id, item),
        _ => Reaching(id, item),
    };

    public double OutOf(BuildableId id, ItemId item) => world.Find(id) switch
    {
        Logistics => Carries(id, item),
        Provider { Offer: { } offer } when offer.Item == item => offer.PerMinute.ToDouble() - Spare(id, item),
        Provider => Delivered(id, item),
        { } other => (Machine(id)?.Utilisation ?? 0) * other.ProductionOf(item).ToDouble(),
        null => 0,
    };

    public double MakesMore(BuildableId id, ItemId item) =>
        (1 - (Machine(id)?.Utilisation ?? 0)) * (world.Find(id)?.ProductionOf(item).ToDouble() ?? 0);

    private IReadOnlyDictionary<ItemId, double> Carrying(BuildableId id, HashSet<BuildableId> passed) => world.Find(id) switch
    {
        Logistics { Kind: LogisticsKind.Splitter or LogisticsKind.Merger or LogisticsKind.PipeJunction or LogisticsKind.PipeNetwork } when passed.Add(id) =>
            world.Upstream(id).OfType<Logistics>()
                .SelectMany(from => Carrying(from.Id, passed))
                .GroupBy(flow => flow.Key)
                .ToDictionary(flow => flow.Key, flow => flow.Sum(part => part.Value)),
        Logistics => flowingInto.GetValueOrDefault(id) ?? Nothing,
        _ => Nothing,
    };
}
