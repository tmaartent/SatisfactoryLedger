using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed class Machine : Buildable
{
    public Machine(BuildableId id, Recipe? recipe, ClockSpeed clockSpeed, decimal productionBoost = 1) : base(id)
    {
        ArgumentNullException.ThrowIfNull(clockSpeed);
        ArgumentOutOfRangeException.ThrowIfLessThan(productionBoost, 1);

        Demand = recipe?.Inputs.ToDictionary(input => input.Key, input => input.Value * clockSpeed) ?? [];
        Production = recipe?.Outputs.ToDictionary(output => output.Key, output => output.Value * clockSpeed * productionBoost) ?? [];
        Batches = recipe?.Batches.ToDictionary(batch => batch.Key, batch => batch.Value * productionBoost) ?? [];
        Consumes = Demand.Keys.ToHashSet();
    }

    public IReadOnlyDictionary<ItemId, decimal>? OutputStock { get; init; }

    public override IReadOnlyDictionary<ItemId, Rate> Demand { get; }

    public override IReadOnlyDictionary<ItemId, Rate> Production { get; }

    public IReadOnlyDictionary<ItemId, int> StackSizes { get; init; } = new Dictionary<ItemId, int>();

    public IReadOnlySet<ItemId> Leaving =>
        Produces.Where(item => StackSizes.GetValueOrDefault(item) is > 0 and var stackSize && ShowsLeaving(item, stackSize)).ToHashSet();

    public IReadOnlyDictionary<ItemId, decimal> Batches { get; }

    public override IReadOnlySet<ItemId> Consumes { get; }

    public bool ShowsLeaving(ItemId item, int stackSize) =>
        OutputStock is { } waiting
        && Produces.Contains(item)
        && Consumes.All(input => InputStock.GetValueOrDefault(input) > 0)
        && (Batches.TryGetValue(item, out decimal batch) && batch > 0
            ? waiting.GetValueOrDefault(item) + batch < stackSize
            : waiting.GetValueOrDefault(item) < stackSize);

    public bool ProducesAnyOf(IReadOnlySet<ItemId> items) => Produces.Overlaps(items);
}
