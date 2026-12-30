namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class SlabsInAFactory
{
    private const double DeepestBelowTheMachines = 1500;

    private const double HighestLineOnASlab = 300;

    private readonly PartsByGround parts;

    private readonly FactoryInPlace factory;

    private readonly HashSet<int> used;

    private readonly IReadOnlyList<SlabInAFactory> slabs;

    private readonly List<double> heights = [];

    private readonly Dictionary<int, int> floorOf = [];

    public SlabsInAFactory(IReadOnlyList<Slab> byNumber, PartsByGround parts, FactoryInPlace factory)
    {
        this.parts = parts;
        this.factory = factory;
        var footprint = new FactoryFootprint(factory.Machines);
        double deepest = factory.Machines.Min(machine => machine.Feet) - DeepestBelowTheMachines - Tolerance.Centimetres;
        used = Used(footprint);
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
        HashSet<SlabInAFactory> starting = [.. slabs.Where(slab => slab.StartsAFloor(slabs))];
        foreach (double top in starting.Select(slab => slab.Top).Order())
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

        foreach (SlabInAFactory slab in slabs.OrderBy(slab => slab.Top))
        {
            floorOf[slab.Number] = slab switch
            {
                { IsEmpty: true } => NextFloorAbove(slab),
                { IsUsed: false } => FloorAt(slab.Slab.Underside),
                { Slab.IsWiderThanOneFoundation: false } => FloorAt(slab.Top),
                _ => starting.Contains(slab) ? FloorAt(slab.Top) : FloorUnder(slab),
            };
        }

        ILookup<int, SlabInAFactory> slabsOf = slabs.ToLookup(slab => floorOf[slab.Number]);
        ILookup<int, BuildableId> buildingsOf = factory.Machines.Select(machine => (machine.Id, Floor: FloorOf(MostOften.Of(SlabsUnder(machine)), machine.Feet)))
            .Concat(factory.Logistics.Select(piece => (piece.Id, Floor: FloorOf(SlabUnder(piece.X, piece.Y, piece.Feet), piece.Feet))))
            .OrderBy(building => building.Id.Id, StringComparer.Ordinal)
            .ToLookup(building => building.Floor, building => building.Id);
        Floor FloorAbove(double height, int below) => new(height, UndersideOf(slabsOf[below], height), NumbersOf(slabsOf[below]), [.. buildingsOf[below]]);
        Roof RoofAt(double height, int above) => new(height, UndersideOf(slabsOf[above], height), NumbersOf(slabsOf[above]));
        return new FloorsOfAFactory(
            [.. heights.Select(FloorAbove)],
            slabsOf.Contains(heights.Count) ? RoofAt(slabsOf[heights.Count].Min(slab => slab.Top), heights.Count) : null);
    }

    private static IReadOnlyList<int> NumbersOf(IEnumerable<SlabInAFactory> slabs) => [.. slabs.Select(slab => slab.Number)];

    private static double UndersideOf(IEnumerable<SlabInAFactory> slabs, double height) =>
        slabs.Select(slab => slab.Slab.Underside).Where(underside => underside < height).DefaultIfEmpty(height).Max();

    private HashSet<int> Used(FactoryFootprint footprint)
    {
        IEnumerable<int> underLines = factory.Lines
            .SelectMany(line => line.WhereItCanBeOnASlab)
            .Concat(factory.Logistics.Select(piece => (piece.X, piece.Y, Z: piece.Feet)))
            .Where(point => footprint.Covers(point.X, point.Y))
            .Select(point => SlabUnder(point.X, point.Y, point.Z))
            .OfType<int>();
        return [.. factory.Machines.SelectMany(SlabsUnder), .. underLines];
    }

    private IEnumerable<int> SlabsUnder(StandingMachine machine) => parts
        .SharingMoreThan(Tolerance.Centimetres, new GroundCovered(machine.Footprint), part => part.CarriesFeetAt(machine.Feet))
        .Select(found => found.Slab);

    private int? SlabUnder(double x, double y, double height) =>
        parts.HighestSlabUnder(x, y, height - HighestLineOnASlab, height + Tolerance.Centimetres);

    private int FloorOf(int? slabUnderIt, double feet) =>
        slabUnderIt is { } slab && used.Contains(slab) && floorOf.TryGetValue(slab, out int floor) ? floor : FloorAt(feet);

    private int NextFloorAbove(SlabInAFactory slab) =>
        heights.FindIndex(height => height >= slab.Top - Tolerance.Centimetres) is var next and >= 0 ? next : heights.Count;

    private int FloorUnder(SlabInAFactory slab)
    {
        int byHeight = FloorAt(slab.Top);
        int? highest = null;
        foreach (SlabInAFactory under in slabs)
        {
            if (under.Top < slab.Top && floorOf[under.Number] is var floor && floor <= byHeight && (highest is null || floor > highest)
                && under.Top >= heights[floor] - Tolerance.Centimetres && under.Ground.Meets(slab.Ground))
            {
                highest = floor;
            }
        }

        return highest ?? byHeight;
    }

    private int FloorAt(double height) => Math.Max(0, heights.FindLastIndex(floor => floor <= height + Tolerance.Centimetres));
}
