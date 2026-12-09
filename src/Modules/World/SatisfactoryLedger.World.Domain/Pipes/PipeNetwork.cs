using System.Diagnostics.CodeAnalysis;
using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

internal sealed class PipeNetwork
{
    private readonly Dictionary<BuildableId, PipePart> byId;

    private readonly ILookup<BuildableId, BuildableId> touching;

    private readonly ILookup<BuildableId, BuildableId> putIntoBy;

    private readonly int linkCount;

    private PipeNetwork(
        List<PipePart> parts,
        List<PipeEnd> ends,
        bool isGasLine,
        int linkCount,
        ILookup<BuildableId, BuildableId> touching,
        IReadOnlySet<BuildableId> fed,
        ILookup<BuildableId, BuildableId> putIntoBy)
    {
        Parts = parts;
        Ends = ends;
        IsGasLine = isGasLine;
        Fed = fed;
        Machines = [.. ends.Select(end => end.Building).Distinct()];
        IsUnconnected = ends.All(end => end.IsStation);
        PutIn = Total(ends.Where(end => end.PutsIn));
        byId = parts.ToDictionary(part => part.Id);
        this.linkCount = linkCount;
        this.touching = touching;
        this.putIntoBy = putIntoBy;
    }

    public IReadOnlyList<PipePart> Parts { get; }

    public IReadOnlyList<PipeEnd> Ends { get; }

    public bool IsGasLine { get; }

    public IReadOnlySet<BuildableId> Fed { get; }

    public IReadOnlyList<BuildableId> Machines { get; }

    public bool IsUnconnected { get; }

    public Rate PutIn { get; }

    public IEnumerable<PipePart> FedParts => Parts.Where(part => Fed.Contains(part.Id));

    public bool IsTree => linkCount == Parts.Count - 1;

    public static IEnumerable<PipeNetwork> Of(PipeLayout layout)
    {
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        HashSet<BuildableId> fed = [.. layout.Ends.Where(end => end.PutsIn).Select(end => end.Pipe)];
        ILookup<BuildableId, BuildableId> putIntoBy = layout.Ends.Where(end => end.PutsIn).ToLookup(end => end.Pipe, end => end.Building);
        return layout.Networks.Select(network => new PipeNetwork(
            [.. layout.Parts.Where(part => network.Pieces.Contains(part.Id))],
            [.. layout.Ends.Where(end => network.Pieces.Contains(end.Pipe))],
            network.IsGasLine,
            layout.Links.Count(link => network.Pieces.Contains(link.A)),
            touching,
            fed,
            putIntoBy));
    }

    public static Rate Total(IEnumerable<PipeEnd> ends) =>
        ends.DistinctBy(end => end.Building).Aggregate(Rate.Zero, (sum, end) => sum + (end.Rate ?? Rate.Zero));

    public PipePart this[BuildableId piece] => byId[piece];

    public bool Contains(BuildableId piece) => byId.ContainsKey(piece);

    public bool TryGetPart(BuildableId piece, [NotNullWhen(true)] out PipePart? part) => byId.TryGetValue(piece, out part);

    public IEnumerable<BuildableId> Touching(BuildableId piece) => touching[piece];

    public IEnumerable<BuildableId> PutIntoBy(BuildableId pipe) => putIntoBy[pipe];

    public (BuildableId Junction, BuildableId Arm)? FirstJunction(BuildableId pipe)
    {
        HashSet<BuildableId> seen = [pipe];
        Queue<BuildableId> next = new([pipe]);
        while (next.TryDequeue(out BuildableId? piece))
        {
            byId.TryGetValue(piece, out PipePart? here);
            foreach (BuildableId other in touching[piece].Where(seen.Add))
            {
                if (!byId.TryGetValue(other, out PipePart? there)
                    || (here is { Kind: PipePartKind.Pump, Outlet: { } outlet } && other != outlet)
                    || (there is { Kind: PipePartKind.Pump, Outlet: { } into } && into == piece))
                {
                    continue;
                }

                if (there.Kind == PipePartKind.Junction)
                {
                    return (other, piece);
                }

                next.Enqueue(other);
            }
        }

        return null;
    }

    public Dictionary<BuildableId, BuildableId> BreadthFirst(BuildableId start, BuildableId? avoid = null, Func<PipePart, bool>? goesOn = null)
    {
        Dictionary<BuildableId, BuildableId> cameFrom = new() { [start] = start };
        Queue<BuildableId> next = new([start]);
        while (next.TryDequeue(out BuildableId? piece))
        {
            if (goesOn is not null && !goesOn(byId[piece]))
            {
                continue;
            }

            foreach (BuildableId other in touching[piece].Where(other => other != avoid && byId.ContainsKey(other) && cameFrom.TryAdd(other, piece)))
            {
                next.Enqueue(other);
            }
        }

        return cameFrom;
    }

    public HashSet<BuildableId> Side(BuildableId start, BuildableId avoid) => Reached([start], avoid);

    public HashSet<BuildableId> Reached(List<BuildableId> starts, BuildableId? avoid) => [.. Walk(starts, avoid)];

    public List<BuildableId> Walk(List<BuildableId> starts, BuildableId? avoid)
    {
        HashSet<BuildableId> seen = [.. starts];
        if (avoid is not null)
        {
            seen.Add(avoid);
        }

        List<BuildableId> reached = [.. starts];
        for (int next = 0; next < reached.Count; next++)
        {
            reached.AddRange(touching[reached[next]].Where(seen.Add));
        }

        return reached;
    }
}
