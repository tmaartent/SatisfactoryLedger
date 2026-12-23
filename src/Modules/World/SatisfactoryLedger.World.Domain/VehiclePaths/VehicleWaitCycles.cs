using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.VehiclePaths;

internal static class VehicleWaitCycles
{
    public static IEnumerable<IReadOnlyList<VehicleWait>> Of(VehiclePathLayout layout, IReadOnlyList<Vehicle> vehicles)
    {
        List<(PathBlock Held, HashSet<PathBlock> Wanted, BuildableId Vehicle)> halts = [.. vehicles.SelectMany(vehicle => HaltsOf(layout, vehicle))];
        List<PathBlock> held = [.. halts.Select(halt => halt.Held).Distinct()];
        Dictionary<BuildableId, BuildableId> stopOf = layout.Paths.ToDictionary(path => path.Id, path => path.End);
        return WaitCycleSearch<PathBlock, BuildableId>
            .In(halts
                .SelectMany(halt => held.Where(other => other != halt.Held && halt.Wanted.Contains(other)).Select(other => (halt.Held, other, halt.Vehicle)))
                .Distinct())
            .Where(cycle => !cycle.Places.Any(place => cycle.Places.Any(layout.OverlapsOf(place).Contains)))
            .Select(cycle => cycle.Places.Zip(cycle.Waiting, (place, waiting) => new VehicleWait(stopOf[place.Path], waiting)).ToList());
    }

    private static IEnumerable<(PathBlock Held, HashSet<PathBlock> Wanted, BuildableId Vehicle)> HaltsOf(VehiclePathLayout layout, Vehicle vehicle)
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
