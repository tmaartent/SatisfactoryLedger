namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class PartsByGround
{
    private const double CellSize = 800;

    private readonly Dictionary<(int X, int Y), List<(int Slab, SlabPart Part)>> partsIn = [];

    public PartsByGround(IReadOnlyList<Slab> slabs)
    {
        foreach ((int number, Slab slab) in slabs.Index())
        {
            foreach (SlabPart part in slab.Parts)
            {
                foreach ((int, int) cell in CellsUnder(part.Ground))
                {
                    if (!partsIn.TryGetValue(cell, out List<(int, SlabPart)>? parts))
                    {
                        partsIn[cell] = parts = [];
                    }

                    parts.Add((number, part));
                }
            }
        }
    }

    public IEnumerable<(int Slab, SlabPart Part)> SharingMoreThan(double centimetres, GroundCovered ground, Func<SlabPart, bool> atTheHeight) =>
        InTheBoxAround(ground, atTheHeight).Where(found => ground.SharesMoreThan(centimetres, found.Part.Ground));

    public IEnumerable<(int Slab, SlabPart Part)> InTheBoxAround(GroundCovered ground, Func<SlabPart, bool> atTheHeight)
    {
        foreach ((int X, int Y) cell in CellsUnder(ground))
        {
            if (!partsIn.TryGetValue(cell, out List<(int Slab, SlabPart Part)>? parts))
            {
                continue;
            }

            foreach ((int slab, SlabPart part) in parts)
            {
                if (atTheHeight(part) && cell == FirstCellUnderBoth(ground, part.Ground))
                {
                    yield return (slab, part);
                }
            }
        }
    }

    public int? HighestSlabUnder(double x, double y, double from, double to)
    {
        (int Slab, double Top)? highest = null;
        foreach ((int slab, SlabPart part) in partsIn.GetValueOrDefault((CellOf(x), CellOf(y)), []))
        {
            if (part.Top >= from && part.Top <= to && (highest is not { } known || (part.Top, slab).CompareTo((known.Top, known.Slab)) > 0) && part.Ground.Covers(x, y))
            {
                highest = (slab, part.Top);
            }
        }

        return highest?.Slab;
    }

    private static (int X, int Y) FirstCellUnderBoth(GroundCovered one, GroundCovered other) =>
        (CellOf(Math.Max(one.West, other.West)), CellOf(Math.Max(one.North, other.North)));

    private static IEnumerable<(int X, int Y)> CellsUnder(GroundCovered ground)
    {
        for (int x = CellOf(ground.West); x <= CellOf(ground.East); x++)
        {
            for (int y = CellOf(ground.North); y <= CellOf(ground.South); y++)
            {
                yield return (x, y);
            }
        }
    }

    private static int CellOf(double place) => (int)Math.Floor(place / CellSize);
}
