using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class Generator : ICatalogEntry<Generator>
{
    private List<GeneratorFuel> _fuels = [];

    private Generator(GeneratorId id, string name, decimal powerMegawatts, decimal supplementalLitresPerMegajoule)
    {
        Id = id;
        Name = name;
        PowerMegawatts = powerMegawatts;
        SupplementalLitresPerMegajoule = supplementalLitresPerMegajoule;
    }

    public static Generator Create(GeneratorId id, string name, decimal powerMegawatts, decimal supplementalLitresPerMegajoule, IReadOnlyList<GeneratorFuel> fuels)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(powerMegawatts);
        ArgumentOutOfRangeException.ThrowIfNegative(supplementalLitresPerMegajoule);

        return new Generator(id, name, powerMegawatts, supplementalLitresPerMegajoule) { _fuels = [.. fuels] };
    }

    public GeneratorId Id { get; }

    public string Name { get; private set; }

    public decimal PowerMegawatts { get; private set; }

    public decimal SupplementalLitresPerMegajoule { get; private set; }

    public IReadOnlyList<GeneratorFuel> Fuels => _fuels;

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(Generator fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is a different generator than {this}", nameof(fromGame));
        }

        Name = fromGame.Name;
        PowerMegawatts = fromGame.PowerMegawatts;
        SupplementalLitresPerMegajoule = fromGame.SupplementalLitresPerMegajoule;
        _fuels = [.. fromGame._fuels];
        IsInGame = true;
    }

    public void MarkNoLongerInGame()
    {
        IsInGame = false;
    }

    public override bool Equals(object? obj) => obj is Generator other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}