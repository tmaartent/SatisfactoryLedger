namespace SatisfactoryLedger.World.Domain;

public static class LinesUpstream
{
    public static IReadOnlyList<TLine> Into<TLine>(
        BuildableId id,
        Func<BuildableId, IEnumerable<TLine>> linesInto,
        Func<TLine, BuildableId> idOf,
        Func<TLine, bool> sorts,
        bool pastSorters)
    {
        ArgumentNullException.ThrowIfNull(linesInto);
        ArgumentNullException.ThrowIfNull(idOf);
        ArgumentNullException.ThrowIfNull(sorts);
        List<TLine> lines = [];
        HashSet<BuildableId> visited = [id];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (TLine line in linesInto(current).Where(line => (pastSorters || !sorts(line)) && visited.Add(idOf(line))))
            {
                lines.Add(line);
                queue.Enqueue(idOf(line));
            }
        }

        return lines;
    }
}
