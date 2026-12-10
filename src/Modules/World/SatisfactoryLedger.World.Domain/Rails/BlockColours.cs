namespace SatisfactoryLedger.World.Domain.Rails;

internal static class BlockColours
{
    public static Dictionary<Block, int> Of(IEnumerable<Block> blocks, ILookup<Block, Block> meeting, int colours)
    {
        Dictionary<Block, int> colourOf = [];
        foreach (Block block in blocks)
        {
            HashSet<int> taken = [.. meeting[block].Where(colourOf.ContainsKey).Select(neighbour => colourOf[neighbour])];
            colourOf[block] = Enumerable.Range(0, colours).Where(colour => !taken.Contains(colour)).DefaultIfEmpty(0).First();
        }

        return colourOf;
    }
}
