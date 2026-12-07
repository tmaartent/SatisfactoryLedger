using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class Pump : ICatalogEntry<Pump>
{
    private Pump(PumpId id, string name, decimal designHeadLiftMetres)
    {
        Id = id;
        Name = name;
        DesignHeadLiftMetres = designHeadLiftMetres;
    }

    public static Pump Create(PumpId id, string name, decimal designHeadLiftMetres)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(designHeadLiftMetres);

        return new Pump(id, name, designHeadLiftMetres);
    }

    public PumpId Id { get; }

    public string Name { get; private set; }

    public decimal DesignHeadLiftMetres { get; private set; }

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(Pump fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is a different pump than {this}", nameof(fromGame));
        }

        Name = fromGame.Name;
        DesignHeadLiftMetres = fromGame.DesignHeadLiftMetres;
        IsInGame = true;
    }

    public void MarkNoLongerInGame() => IsInGame = false;

    public override bool Equals(object? obj) => obj is Pump other && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}
