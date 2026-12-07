using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed class Logistics(
    BuildableId id,
    LogisticsKind kind,
    Rate? capacity = null,
    IReadOnlyDictionary<ItemId, decimal>? stock = null,
    IReadOnlyList<SortRule>? sortRules = null,
    IReadOnlyList<int>? inputPriorities = null) : Buildable(id)
{
    public IReadOnlyList<int> InputPriorities { get; } = inputPriorities ?? [];

    public IReadOnlyList<SortRule> SortRules { get; } = sortRules ?? [];

    public LogisticsKind Kind { get; } = kind;

    public Rate? Capacity { get; } = capacity;

    public IReadOnlyDictionary<ItemId, decimal> Stock { get; } = stock ?? new Dictionary<ItemId, decimal>();

    public bool IsBelt => Kind is LogisticsKind.Belt or LogisticsKind.Lift;

    public bool CarriesFluids =>
        Kind is LogisticsKind.Pipe or LogisticsKind.PipeJunction or LogisticsKind.PipeNetwork or LogisticsKind.FluidBuffer;

    public Inventory? Inventory { get; init; }

    public IReadOnlyDictionary<ItemId, decimal> Carrying { get; init; } = new Dictionary<ItemId, decimal>();

    public override IReadOnlyDictionary<ItemId, Rate> Demand => NoRates;

    public override IReadOnlyDictionary<ItemId, Rate> Production => NoRates;

    public override IReadOnlySet<ItemId> Consumes => NoItems;
}