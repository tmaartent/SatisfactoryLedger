namespace SatisfactoryLedger.World.Domain.Arrangement;

public sealed record ArrangementProblem(
    IReadOnlyList<ArrangedFactory> Factories,
    IReadOnlyList<FixedPlace> Fixed,
    IReadOnlyList<ArrangementLink> Links,
    GridRectangle Area,
    int GapX,
    int GapY,
    int Together)
{
    public int FreeCells
    {
        get
        {
            bool[] blocked = new bool[Area.Width * Area.Depth];
            foreach (FixedPlace place in Fixed.Where(place => place.Blocks))
            {
                for (int y = Math.Max(place.Space.Y, Area.Y); y < Math.Min(place.Space.Y + place.Space.Depth, Area.Y + Area.Depth); y++)
                {
                    for (int x = Math.Max(place.Space.X, Area.X); x < Math.Min(place.Space.X + place.Space.Width, Area.X + Area.Width); x++)
                    {
                        blocked[((y - Area.Y) * Area.Width) + (x - Area.X)] = true;
                    }
                }
            }

            return blocked.Count(plot => !plot);
        }
    }

    public bool HasRoom => Factories.Sum(factory => factory.Now.Width * factory.Now.Depth) <= FreeCells;

    public double CostNow => CostOf(Factories.ToDictionary(factory => factory.Id, factory => factory.Now));

    public double CostOf(IReadOnlyDictionary<string, GridRectangle> places)
    {
        Dictionary<string, GridRectangle> all = Fixed.ToDictionary(place => place.Id, place => place.Space);
        foreach ((string id, GridRectangle place) in places)
        {
            all[id] = place;
        }

        return Links.Sum(link => link.BeltsAndPipes * (link.WeightPercent / 100.0) * (TwiceTheDistance(all[link.From], all[link.To]) / 2.0));
    }

    private static long TwiceTheDistance(GridRectangle a, GridRectangle b) =>
        Math.Abs(a.DoubleCentreX - b.DoubleCentreX) + Math.Abs(a.DoubleCentreY - b.DoubleCentreY);
}
