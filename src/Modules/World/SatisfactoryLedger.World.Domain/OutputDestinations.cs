using SatisfactoryLedger.World.Domain.Tracing;

namespace SatisfactoryLedger.World.Domain;

public static class OutputDestinations
{
    public static IReadOnlyDictionary<BuildableId, double> Of(
        WorldGraph world, BuildableId from, ItemId item, double perMinute, FlowReadings readings)
    {
        Dictionary<BuildableId, double> ends = [];
        Follow(from, perMinute, []);
        return ends;

        void Follow(BuildableId at, double amount, HashSet<BuildableId> passed)
        {
            if (world.Find(at) is not Logistics)
            {
                Reach(at, amount);
                return;
            }

            HashSet<BuildableId> here = [.. passed, at];
            List<BuildableId> onwards = [.. world.Downstream(at).Select(next => next.Id).Distinct().Where(next => !here.Contains(next))];
            if (onwards.Count == 0)
            {
                if (!world.Downstream(at).Any())
                {
                    Reach(at, amount);
                }

                return;
            }

            double total = onwards.Sum(next => readings.Into(next, item));
            foreach (BuildableId next in onwards)
            {
                double share = total > 0 ? readings.Into(next, item) / total : 1.0 / onwards.Count;
                Follow(next, amount * share, here);
            }
        }

        void Reach(BuildableId end, double amount) => ends[end] = ends.GetValueOrDefault(end) + amount;
    }
}
