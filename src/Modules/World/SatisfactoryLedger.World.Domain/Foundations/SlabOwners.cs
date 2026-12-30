namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class SlabOwners
{
    private readonly IReadOnlyList<Slab> slabs;

    private readonly PartsByGround parts;

    private readonly HashSet<Guid>[] on;

    private readonly HashSet<Guid>[] below;

    public SlabOwners(IReadOnlyList<Slab> slabs, PartsByGround parts, IEnumerable<StandingMachine> machines)
    {
        this.slabs = slabs;
        this.parts = parts;
        on = [.. slabs.Select(_ => new HashSet<Guid>())];
        below = [.. slabs.Select(_ => new HashSet<Guid>())];
        foreach (StandingMachine machine in machines)
        {
            if (machine.Factory is { } factory)
            {
                Place(machine, factory);
            }
        }
    }

    public IReadOnlyList<Guid?> OfEachSlab()
    {
        var owners = new Guid?[slabs.Count];
        for (int slab = slabs.Count - 1; slab >= 0; slab--)
        {
            owners[slab] = (on[slab].Count == 0 ? OwnerOfWhatLiesOn(slab, owners) : null) ?? OwnerByItsMachines(slab);
        }

        return owners;
    }

    private void Place(StandingMachine machine, Guid factory)
    {
        var ground = new GroundCovered(machine.Footprint);
        foreach (IGrouping<int, SlabPart> slab in parts
            .SharingMoreThan(Tolerance.Centimetres, ground, part => part.Top >= machine.Feet - Tolerance.Centimetres)
            .GroupBy(found => found.Slab, found => found.Part))
        {
            bool restsOnIt = slab.Any(part => part.CarriesFeetAt(machine.Feet));
            (restsOnIt ? on : below)[slab.Key].Add(factory);
        }
    }

    private Guid? OwnerByItsMachines(int slab) => on[slab].Count switch
    {
        0 => below[slab].Count == 1 ? below[slab].Single() : null,
        1 => below[slab].Contains(on[slab].Single()) ? on[slab].Single() : null,
        _ => null,
    };

    private Guid? OwnerOfWhatLiesOn(int slab, Guid?[] owners) => slabs[slab].Parts
        .SelectMany(part => parts
            .InTheBoxAround(part.Ground, upper => Math.Abs(upper.Underside - part.Top) <= Tolerance.Centimetres)
            .Where(upper => upper.Slab > slab && owners[upper.Slab] is not null && part.Ground.SharesMoreThan(Tolerance.ShortestSharedEdge, upper.Part.Ground))
            .Select(upper => upper.Slab)
            .Distinct())
        .CountBy(upper => upper)
        .OrderByDescending(upper => upper.Value)
        .ThenBy(upper => upper.Key)
        .Select(upper => owners[upper.Key])
        .FirstOrDefault();
}
