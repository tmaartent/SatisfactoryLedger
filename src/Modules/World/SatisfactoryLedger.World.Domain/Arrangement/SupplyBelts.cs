namespace SatisfactoryLedger.World.Domain.Arrangement;

public static class SupplyBelts
{
    private const double TogetherCentimetres = 5000;

    public static IReadOnlyList<IReadOnlyList<Supply>> Merge(IEnumerable<Supply> supplies, double capacity)
    {
        ArgumentNullException.ThrowIfNull(supplies);
        List<Supply> left = [.. supplies.OrderByDescending(supply => supply.PerMinute).ThenBy(supply => supply.Id, StringComparer.Ordinal)];
        List<IReadOnlyList<Supply>> belts = [];
        while (left.Count > 0)
        {
            Supply first = left[0];
            left.RemoveAt(0);
            List<Supply> belt = [first];
            double carried = first.PerMinute;
            double Distance(Supply supply) => Math.Abs(supply.X - first.X) + Math.Abs(supply.Y - first.Y);
            foreach (Supply next in left.Where(supply => Distance(supply) <= TogetherCentimetres).OrderBy(Distance).ToList())
            {
                if (carried + next.PerMinute <= capacity)
                {
                    belt.Add(next);
                    carried += next.PerMinute;
                    left.Remove(next);
                }
            }

            belts.Add(belt);
        }

        return belts;
    }

    public static IReadOnlyList<double> Loads(double perMinute, double capacity)
    {
        List<double> loads = [];
        for (double left = perMinute; left > 0; left -= capacity)
        {
            loads.Add(Math.Min(left, capacity));
        }

        return loads;
    }
}
