namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class SlabsInAFactory
{
    private const double DeepestBelowTheMachines = 1500;

    private const double HighestLineOnASlab = 300;

    private readonly PartsByGround parts;

    private readonly FactoryInPlace factory;

    private readonly IReadOnlyList<SlabInAFactory> slabs;

    private readonly List<double> heights = [];

    public SlabsInAFactory(IReadOnlyList<Slab> byNumber, PartsByGround parts, FactoryInPlace factory)
    {
        this.parts = parts;
        this.factory = factory;
        var footprint = new FactoryFootprint(factory.Machines);
        double deepest = factory.Machines.Min(machine => machine.Feet) - DeepestBelowTheMachines - Tolerance.Centimetres;
        HashSet<int> used = Used(footprint);
        slabs =
        [
            .. parts.InTheBoxAround(footprint.Outline, part => part.Top >= deepest)
                .GroupBy(found => found.Slab, found => found.Part)
                .OrderBy(slab => slab.Key)
                .Select(slab => new SlabInAFactory(slab.Key, byNumber[slab.Key], footprint.InsideOf(slab), used.Contains(slab.Key)))
                .Where(slab => slab.Squares > 0),
        ];
    }

    public FloorsOfAFactory Floors()
    {
        foreach (double top in slabs.Where(slab => slab.StartsAFloor(slabs)).Select(slab => slab.Top).Order())
        {
            if (heights.Count == 0 || SlabInAFactory.IsAFloorHigher(top, heights[^1]))
            {
                heights.Add(top);
            }
        }

        if (heights.Count < 2)
        {
            return FloorsOfAFactory.None;
        }

        ILookup<int, int> slabsOf = slabs.ToLookup(FloorOf, slab => slab.Number);
        ILookup<int, BuildableId> buildingsOf = factory.Machines.Select(machine => (machine.Id, machine.Feet))
            .Concat(factory.Logistics.Select(piece => (piece.Id, piece.Feet)))
            .OrderBy(building => building.Id.Id, StringComparer.Ordinal)
            .ToLookup(building => FloorAt(building.Feet), building => building.Id);
        List<SlabInAFactory> roof = [.. slabs.Where(slab => FloorOf(slab) == heights.Count)];
        return new FloorsOfAFactory(
            [.. heights.Select((height, floor) => new Floor(height, [.. slabsOf[floor]], [.. buildingsOf[floor]]))],
            roof.Count == 0 ? null : new Roof(roof.Min(slab => slab.Top), [.. roof.Select(slab => slab.Number)]));
    }

    private HashSet<int> Used(FactoryFootprint footprint)
    {
        IEnumerable<int> underMachines = factory.Machines.SelectMany(machine => parts
            .SharingMoreThan(Tolerance.Centimetres, new GroundCovered(machine.Footprint), part => part.CarriesFeetAt(machine.Feet))
            .Select(found => found.Slab));
        IEnumerable<int?> underLines = factory.AlongItsConnections
            .Concat(factory.Logistics.Select(piece => (piece.X, piece.Y, Z: piece.Feet)))
            .Where(point => footprint.Covers(point.X, point.Y))
            .Select(point => parts.HighestSlabUnder(point.X, point.Y, point.Z - HighestLineOnASlab, point.Z + Tolerance.Centimetres));
        return [.. underMachines, .. underLines.OfType<int>()];
    }

    private int FloorOf(SlabInAFactory slab)
    {
        if (!slab.IsEmpty)
        {
            return FloorAt(slab.IsUsed ? slab.Top : slab.Slab.Underside);
        }

        int next = heights.FindIndex(height => height >= slab.Top - Tolerance.Centimetres);
        return next < 0 ? heights.Count : next;
    }

    private int FloorAt(double height) => Math.Max(0, heights.FindLastIndex(floor => floor <= height + Tolerance.Centimetres));
}
