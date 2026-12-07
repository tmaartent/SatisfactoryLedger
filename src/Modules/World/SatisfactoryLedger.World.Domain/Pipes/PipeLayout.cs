namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>The pipe networks of a world, as the design risks read them (#133).</summary>
/// <param name="Links">Which pieces touch, either way round.</param>
/// <param name="Ends">The buildings at the ends of its pipes.</param>
public sealed record PipeLayout(IReadOnlyCollection<PipePart> Parts, IReadOnlyCollection<(BuildableId A, BuildableId B)> Links, IReadOnlyCollection<PipeEnd> Ends)
{
    /// <summary>The pipe networks: each the set of pieces that touch, every piece in exactly one (BR-A6).</summary>
    public IReadOnlyList<IReadOnlySet<BuildableId>> Networks()
    {
        ILookup<BuildableId, BuildableId> touching = Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> seen = [];
        List<IReadOnlySet<BuildableId>> networks = [];
        foreach (PipePart start in Parts.Where(part => seen.Add(part.Id)))
        {
            List<BuildableId> network = [start.Id];
            for (int next = 0; next < network.Count; next++)
            {
                network.AddRange(touching[network[next]].Where(seen.Add));
            }

            networks.Add(network.ToHashSet());
        }

        return networks;
    }
}
