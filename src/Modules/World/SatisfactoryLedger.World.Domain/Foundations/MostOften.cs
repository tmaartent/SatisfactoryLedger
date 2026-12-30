namespace SatisfactoryLedger.World.Domain.Foundations;

internal static class MostOften
{
    public static int? Of(IEnumerable<int> slabs) => slabs
        .CountBy(slab => slab)
        .OrderByDescending(slab => slab.Value)
        .ThenBy(slab => slab.Key)
        .Select(slab => (int?)slab.Key)
        .FirstOrDefault();
}
