namespace SatisfactoryLedger.World.Domain;

public static class LinesUpstream
{
    public static IReadOnlyList<TLine> Into<TLine>(BuildableId id, Func<BuildableId, IEnumerable<TLine>> linesInto, Func<TLine, BuildableId> idOf)
    {
        ArgumentNullException.ThrowIfNull(linesInto);
        ArgumentNullException.ThrowIfNull(idOf);
        List<TLine> lines = [];
        HashSet<BuildableId> visited = [id];
        Queue<BuildableId> queue = new([id]);
        while (queue.TryDequeue(out BuildableId? current))
        {
            foreach (TLine line in linesInto(current).Where(line => visited.Add(idOf(line))))
            {
                lines.Add(line);
                queue.Enqueue(idOf(line));
            }
        }

        return lines;
    }
}
