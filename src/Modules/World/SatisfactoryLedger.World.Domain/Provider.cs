using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed class Provider(
    BuildableId id,
    ItemOffer? offer = null,
    IReadOnlyDictionary<ItemId, decimal>? stock = null,
    IReadOnlySet<ItemId>? burns = null,
    FuelBurn? fuelBurn = null) : Buildable(id)
{
    public ItemOffer? Offer { get; } = offer;

    public IReadOnlySet<ItemId> Burns { get; } = burns ?? new HashSet<ItemId>();

    public FuelBurn FuelBurn { get; } = fuelBurn ?? new FuelBurn.NotKnown();

    public IReadOnlyDictionary<ItemId, decimal> Stock { get; } = stock ?? new Dictionary<ItemId, decimal>();

    public Inventory? Inventory { get; init; }

    public BuildableId? FuelBelt { get; init; }

    public bool IsStation { get; init; }

    public override IReadOnlyDictionary<ItemId, Rate> Demand { get; } = Burning(burns ?? NoItems, fuelBurn);

    public override IReadOnlyDictionary<ItemId, Rate> Production => NoRates;

    public override IReadOnlySet<ItemId> Consumes { get; } = Fuelled(burns ?? NoItems, fuelBurn);
}