using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class Storage : ICatalogEntry<Storage>
{
    private Storage(StorageId id, string name, int slots, decimal fluidCubicMetres)
    {
        Id = id;
        Name = name;
        Slots = slots;
        FluidCubicMetres = fluidCubicMetres;
    }

    public static Storage Create(StorageId id, string name, int slots, decimal fluidCubicMetres)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegative(slots);
        ArgumentOutOfRangeException.ThrowIfNegative(fluidCubicMetres);
        if (slots == 0 && fluidCubicMetres == 0)
        {
            throw new ArgumentException($"{id.Id} holds nothing: it needs slots or a fluid volume", nameof(slots));
        }

        return new Storage(id, name, slots, fluidCubicMetres);
    }

    public StorageId Id { get; }

    public string Name { get; private set; }

    public int Slots { get; private set; }

    public decimal FluidCubicMetres { get; private set; }

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(Storage fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is a different storage than {this}", nameof(fromGame));
        }

        Name = fromGame.Name;
        Slots = fromGame.Slots;
        FluidCubicMetres = fromGame.FluidCubicMetres;
        IsInGame = true;
    }

    public void MarkNoLongerInGame() => IsInGame = false;

    public override bool Equals(object? obj) => obj is Storage other && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}
