using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public abstract class Buildable
{
    private protected static readonly IReadOnlyDictionary<ItemId, Rate> NoRates = new Dictionary<ItemId, Rate>();
    private protected static readonly IReadOnlySet<ItemId> NoItems = new HashSet<ItemId>();
    private static readonly IReadOnlyDictionary<ItemId, decimal> NoStock = new Dictionary<ItemId, decimal>();

    private IReadOnlySet<ItemId>? _produces;

    private protected Buildable(BuildableId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        Id = id;
    }

    public BuildableId Id { get; }

    public IReadOnlyDictionary<ItemId, decimal> InputStock { get; init; } = NoStock;

    public abstract IReadOnlyDictionary<ItemId, Rate> Demand { get; }

    public abstract IReadOnlyDictionary<ItemId, Rate> Production { get; }

    public abstract IReadOnlySet<ItemId> Consumes { get; }

    public Rate DemandOf(ItemId item) => Demand.GetValueOrDefault(item) ?? Rate.Zero;

    public Rate ProductionOf(ItemId item) => Production.GetValueOrDefault(item) ?? Rate.Zero;

    public IReadOnlySet<ItemId> Produces => _produces ??= Production.Keys.ToHashSet();

    public bool Makes(ItemId item) => Produces.Contains(item);

    public virtual bool Accepts(ItemId item) => Consumes.Contains(item);

    public override string ToString() => $"{GetType().Name} {Id}";

    private protected static IReadOnlyDictionary<ItemId, Rate> Burning(IReadOnlySet<ItemId> burns, FuelBurn? burn) =>
        burn is FuelBurn.Known known && burns.Count == 1 ? new Dictionary<ItemId, Rate> { [burns.Single()] = known.PerMinute } : NoRates;

    private protected static IReadOnlySet<ItemId> Fuelled(IReadOnlySet<ItemId> burns, FuelBurn? burn) =>
        burn is FuelBurn.NoDroneRefuels ? NoItems : burns;
}
