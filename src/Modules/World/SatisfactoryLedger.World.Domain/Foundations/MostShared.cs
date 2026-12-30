namespace SatisfactoryLedger.World.Domain.Foundations;

internal static class MostShared
{
    public static int? Of(IEnumerable<(int? Slab, double Shared, bool AtACorner)> contacts) => contacts
        .Where(contact => contact.Slab is not null && contact.Shared >= (contact.AtACorner ? 0 : Tolerance.ShortestSharedEdge))
        .GroupBy(contact => contact.Slab, contact => contact.Shared)
        .OrderByDescending(slab => Math.Round(slab.Sum()))
        .ThenBy(slab => slab.Key)
        .FirstOrDefault()?.Key;
}
