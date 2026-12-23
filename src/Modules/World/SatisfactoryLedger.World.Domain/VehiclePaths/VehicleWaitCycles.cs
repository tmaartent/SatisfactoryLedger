using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

internal static class VehicleWaitCycles
{
    public static IEnumerable<IReadOnlyList<VehicleWait>> Of(VehiclePathLayout layout, IReadOnlyList<Vehicle> vehicles)
    {
        List<(PathBlock Held, HashSet<PathBlock> Wanted, BuildableId Vehicle)> stands = [.. vehicles.SelectMany(vehicle => StandsOf(layout, vehicle))];
        List<PathBlock> held = [.. stands.Select(stand => stand.Held).Distinct()];
        Dictionary<BuildableId, BuildableId> stopOf = layout.Paths.ToDictionary(path => path.Id, path => path.End);
        return WaitCycleSearch<PathBlock, BuildableId>
            .In(stands
                .SelectMany(stand => held.Where(other => other != stand.Held && stand.Wanted.Contains(other)).Select(other => (stand.Held, other, stand.Vehicle)))
                .Distinct())
            .Where(cycle => !cycle.Places.Any(place => cycle.Places.Any(layout.OverlapsOf(place).Contains)))
            .Select(cycle => cycle.Places.Zip(cycle.Waiting, (place, waiting) => new VehicleWait(stopOf[place.Path], waiting)).ToList())
            .Where(waits => waits.DistinctBy(wait => wait.Stop).Count() == waits.Count)
            .GroupBy(waits => waits.Select(wait => wait.Stop).ToHashSet(), HashSet<BuildableId>.CreateSetComparer())
            .Select(OncePerStop);
    }

    private static List<VehicleWait> OncePerStop(IEnumerable<List<VehicleWait>> sameStops)
    {
        ILookup<BuildableId, BuildableId> waitingAt = sameStops
            .SelectMany(waits => waits)
            .SelectMany(wait => wait.Vehicles.Select(vehicle => (wait.Stop, Vehicle: vehicle)))
            .Distinct()
            .OrderBy(waiting => waiting.Vehicle.Id, StringComparer.Ordinal)
            .ToLookup(waiting => waiting.Stop, waiting => waiting.Vehicle);
        return [.. sameStops.First().Select(wait => new VehicleWait(wait.Stop, [.. waitingAt[wait.Stop]]))];
    }

    private static IEnumerable<(PathBlock Held, HashSet<PathBlock> Wanted, BuildableId Vehicle)> StandsOf(VehiclePathLayout layout, Vehicle vehicle)
    {
        IReadOnlyList<VehicleLeg> legs = layout.RouteOf(vehicle).Legs;
        for (int i = 0; i < legs.Count; i++)
        {
            if (legs[i].Paths is [.., VehiclePath arriving] && BlocksOf(arriving).Last() is var held && layout.OverlapsOf(held).Count > 0)
            {
                IEnumerable<PathBlock> run = legs[(i + 1) % legs.Count].Paths.SelectMany(BlocksOf).TakeWhile(block => layout.OverlapsOf(block).Count > 0);
                yield return (held, [.. run.SelectMany(block => layout.OverlapsOf(block).Append(block))], vehicle.Id);
            }
        }
    }

    private static IEnumerable<PathBlock> BlocksOf(VehiclePath path) =>
        Enumerable.Range(0, Math.Max(1, path.BlockCount ?? 0)).Select(index => new PathBlock(path.Id, index));
}
