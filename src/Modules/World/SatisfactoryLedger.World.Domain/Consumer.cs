using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public sealed class Consumer(
    BuildableId id,
    IReadOnlySet<ItemId>? burns = null,
    Generation? generation = null,
    bool takesLeftoversOnly = false,
    FuelBurn? fuelBurn = null) : Buildable(id)
{
    public bool TakesLeftoversOnly { get; } = takesLeftoversOnly;

    public IReadOnlySet<ItemId> Burns { get; } = burns ?? new HashSet<ItemId>();

    public FuelBurn FuelBurn { get; } = fuelBurn ?? new FuelBurn.NotKnown();

    public bool IsGenerator { get; init; }

    public Generation? Generation { get; } = generation;

    public bool BurnsKnownFuel => Generation is not null;

    public Inventory? Inventory { get; init; }

    public BuildableId? FuelBelt { get; init; }

    public override IReadOnlyDictionary<ItemId, Rate> Demand { get; } = generation is { } burning ? Needs(burning) : Burning(burns ?? NoItems, fuelBurn);

    public override IReadOnlyDictionary<ItemId, Rate> Production { get; } =
        generation is { Byproduct: { } waste, Leaves: var leaves } && leaves > Rate.Zero ? new Dictionary<ItemId, Rate> { [waste] = leaves } : NoRates;

    public override IReadOnlySet<ItemId> Consumes { get; } =
        generation is { } fuelled ? Needs(fuelled).Keys.ToHashSet() : Fuelled(burns ?? NoItems, fuelBurn);

    public override bool Accepts(ItemId item) => !BurnsKnownFuel || base.Accepts(item);

    private static Dictionary<ItemId, Rate> Needs(Generation generation)
    {
        Dictionary<ItemId, Rate> needs = new() { [generation.Fuel] = generation.Burns };
        if (generation.Supplemental is { } water && generation.SupplementalNeeded > Rate.Zero)
        {
            needs[water] = generation.SupplementalNeeded;
        }

        return needs;
    }
}