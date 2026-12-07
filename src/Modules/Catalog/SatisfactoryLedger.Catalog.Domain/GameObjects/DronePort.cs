using SatisfactoryLedger.Catalog.Domain.Import;

namespace SatisfactoryLedger.Catalog.Domain.GameObjects;

public class DronePort : ICatalogEntry<DronePort>
{
    private List<DroneFuel> _fuels = [];

    private DronePort(DronePortId id, string name, decimal tripEnergyMegajoules, decimal tripEnergyPerMetreMegajoules)
    {
        Id = id;
        Name = name;
        TripEnergyMegajoules = tripEnergyMegajoules;
        TripEnergyPerMetreMegajoules = tripEnergyPerMetreMegajoules;
    }

    public static DronePort Create(DronePortId id, string name, decimal tripEnergyMegajoules, decimal tripEnergyPerMetreMegajoules, IReadOnlyList<DroneFuel> fuels)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tripEnergyMegajoules);
        ArgumentOutOfRangeException.ThrowIfNegative(tripEnergyPerMetreMegajoules);

        return new DronePort(id, name, tripEnergyMegajoules, tripEnergyPerMetreMegajoules) { _fuels = [.. fuels] };
    }

    public DronePortId Id { get; }

    public string Name { get; private set; }

    public decimal TripEnergyMegajoules { get; private set; }

    public decimal TripEnergyPerMetreMegajoules { get; private set; }

    public IReadOnlyList<DroneFuel> Fuels => _fuels;

    public bool IsInGame { get; private set; } = true;

    public void UpdateFromGame(DronePort fromGame)
    {
        if (!Equals(fromGame))
        {
            throw new ArgumentException($"{fromGame} is a different drone port than {this}", nameof(fromGame));
        }

        Name = fromGame.Name;
        TripEnergyMegajoules = fromGame.TripEnergyMegajoules;
        TripEnergyPerMetreMegajoules = fromGame.TripEnergyPerMetreMegajoules;
        _fuels = [.. fromGame._fuels];
        IsInGame = true;
    }

    public void MarkNoLongerInGame()
    {
        IsInGame = false;
    }

    public override bool Equals(object? obj) => obj is DronePort other && Id.Equals(other.Id);

    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString() => Id.Id;
}