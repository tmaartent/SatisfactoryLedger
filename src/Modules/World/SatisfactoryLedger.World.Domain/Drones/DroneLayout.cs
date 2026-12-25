using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Drones;

public sealed class DroneLayout
{
    private readonly Dictionary<BuildableId, DronePort> portById;

    public DroneLayout(IReadOnlyCollection<DronePort> ports, IReadOnlyCollection<Drone> drones)
    {
        ArgumentNullException.ThrowIfNull(ports);
        ArgumentNullException.ThrowIfNull(drones);
        portById = ports.ToDictionary(port => port.Id);
        Ports = [.. ports.OrderBy(port => port.Name, ByName).ThenBy(port => port.Id.Id, StringComparer.Ordinal)];
        Drones =
        [
            .. drones
                .OrderBy(drone => PortOf(drone.Home).Name, ByName)
                .ThenBy(drone => FlightOf(drone) is { } flight ? portById.GetValueOrDefault(flight.Paired)?.Name : null, ByName)
                .ThenBy(drone => drone.Id.Id, StringComparer.Ordinal),
        ];
    }

    private static IComparer<string?> ByName { get; } = Comparer<string?>.Create((a, b) =>
        string.IsNullOrEmpty(a).CompareTo(string.IsNullOrEmpty(b)) is var nameless and not 0
            ? nameless
            : StringComparer.OrdinalIgnoreCase.Compare(a, b));

    public IReadOnlyList<DronePort> Ports { get; }

    public IReadOnlyList<Drone> Drones { get; }

    public DronePort PortOf(BuildableId id) =>
        portById.GetValueOrDefault(id) ?? throw new ArgumentException($"The layout holds no drone port {id.Id}", nameof(id));

    public DroneFlight? FlightOf(Drone drone)
    {
        ArgumentNullException.ThrowIfNull(drone);
        return PortOf(drone.Home).Route is { } route ? new DroneFlight(drone.Home, route) : null;
    }

    public IReadOnlyList<Drone> DronesUsing(BuildableId port) =>
        [.. Drones.Where(drone => drone.Home == port || FlightOf(drone)?.Paired == port)];

    public IReadOnlyList<Drone> DronesFlyingFrom(BuildableId home) =>
        [.. Drones.Where(drone => drone.Home == home && FlightOf(drone) is not null)];

    public IReadOnlyDictionary<BuildableId, FuelBurn> FuelBurns(DroneTripCost cost, Func<ItemId, decimal?> energyOf)
    {
        ArgumentNullException.ThrowIfNull(energyOf);
        return Ports
            .Where(port => port.FuelInSlot is not null)
            .ToDictionary(port => port.Id, port => BurnAt(port.Id, cost, energyOf(port.FuelInSlot!)));
    }

    private FuelBurn BurnAt(BuildableId port, DroneTripCost cost, decimal? fuelEnergy)
    {
        List<Rate?> burnt =
        [
            .. DronesUsing(port)
                .Select(FlightOf)
                .OfType<DroneFlight>()
                .Where(flight => Refuelling.RefuelsAt(flight, HasFuel) == port)
                .DistinctBy(flight => flight.Home)
                .Select(flight => fuelEnergy is { } energy ? flight.Route.FuelPerMinute(cost, energy) : null),
        ];
        return burnt.Count == 0 ? new FuelBurn.NoOneRefuels.NoDroneRefuels()
            : burnt.Any(rate => rate is null) ? new FuelBurn.NotKnown()
            : new FuelBurn.Known(burnt.OfType<Rate>().Aggregate((sum, rate) => sum + rate));
    }

    private bool HasFuel(BuildableId port) => portById.GetValueOrDefault(port)?.FuelInSlot is not null;
}
