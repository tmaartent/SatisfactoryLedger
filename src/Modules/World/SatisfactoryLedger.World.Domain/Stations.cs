namespace SatisfactoryLedger.World.Domain;

public sealed class Stations(WorldGraph world)
{
    public bool CanRefuel(StationFuel fuel)
    {
        ArgumentNullException.ThrowIfNull(fuel);
        return fuel.InSlot.Count > 0
            || (fuel.Belt is { } belt && LinesInto(belt, pastSorters: true).Prepend(world.Find(belt)).OfType<Logistics>().SelectMany(HeldOn).Any());
    }

    public IReadOnlySet<ItemId> BeltsBring(Station station)
    {
        ArgumentNullException.ThrowIfNull(station);
        return station switch
        {
            Station.DronePort port => LinesInto(port.Id, pastSorters: true, except: port.FuelBelt).SelectMany(HeldOn).ToHashSet(),
            _ => LinesInto(station.Id, pastSorters: false).SelectMany(line => Holding.Of(line.Carrying)).Except(FuelOf(station.Id)).ToHashSet(),
        };
    }

    private IReadOnlySet<ItemId> FuelOf(BuildableId station) => world.Find(station) switch
    {
        Provider provider => provider.Burns,
        Consumer consumer => consumer.Burns,
        _ => new HashSet<ItemId>(),
    };

    private List<Logistics> LinesInto(BuildableId id, bool pastSorters, BuildableId? except = null)
    {
        List<Logistics> lines = [];
        HashSet<BuildableId> visited = except is null ? [id] : [id, except];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (Logistics line in world.Upstream(current).OfType<Logistics>()
                .Where(line => (pastSorters || line.SortRules.Count == 0) && visited.Add(line.Id)))
            {
                lines.Add(line);
                queue.Enqueue(line.Id);
            }
        }

        return lines;
    }

    private static IEnumerable<ItemId> HeldOn(Logistics line) => Holding.Of(line.Carrying).Concat(Holding.Of(line.Stock));
}
