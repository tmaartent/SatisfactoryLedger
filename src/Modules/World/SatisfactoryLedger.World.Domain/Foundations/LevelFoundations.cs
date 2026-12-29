namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class LevelFoundations
{
    private readonly TopFace?[] faces;

    private readonly LevelPlace[] places;

    private readonly PlacesNearby nearby;

    private readonly int?[] slabs;

    public LevelFoundations(TopFace?[] faces, double widestPiece)
    {
        this.faces = faces;
        places = new LevelPlace[faces.Length];
        nearby = new PlacesNearby(widestPiece);
        List<int> level = [.. Enumerable.Range(0, faces.Length).Where(piece => faces[piece] is { IsLevel: true })];
        foreach (int piece in level)
        {
            places[piece] = faces[piece]!.Place();
            nearby.Add(piece, places[piece].Middle);
        }

        slabs = NumberedFromTheLowestUp(level, Joined(level));
    }

    public int? SlabOf(int piece) => slabs[piece];

    public int? SlabAt(IEnumerable<Edge> edges) => MostShared.Of(
        edges.SelectMany(edge => nearby.Near(edge.Middle).Select(piece => (slabs[piece], places[piece].SharedWith(edge), edge.IsCorner))));

    private JoinedPieces Joined(List<int> level)
    {
        var joined = new JoinedPieces(faces.Length);
        foreach (int piece in level)
        {
            foreach (int other in nearby.Near(places[piece].Middle))
            {
                if (other > piece && joined.GroupOf(piece) != joined.GroupOf(other) && ShareAnEdge(piece, other))
                {
                    joined.Join(piece, other);
                }
            }
        }

        return joined;
    }

    private bool ShareAnEdge(int one, int other) =>
        Math.Abs(places[one].Middle.Z - places[other].Middle.Z) <= Tolerance.Centimetres
        && (HasASideAlong(one, other) || HasASideAlong(other, one));

    private bool HasASideAlong(int one, int other)
    {
        LevelPlace place = places[other];
        double height = place.Middle.Z;
        return faces[one]!.Sides.Any(side =>
            place.SharedWith(new Edge(side.From with { Z = height }, side.To with { Z = height })) >= Tolerance.ShortestSharedEdge);
    }

    private int?[] NumberedFromTheLowestUp(List<int> level, JoinedPieces joined)
    {
        var numbers = new int?[faces.Length];
        int number = 0;
        foreach (IGrouping<int, int> slab in level
            .GroupBy(joined.GroupOf)
            .OrderBy(slab => slab.Min(piece => (places[piece].Middle.Z, places[piece].Middle.X, places[piece].Middle.Y))))
        {
            foreach (int piece in slab)
            {
                numbers[piece] = number;
            }

            number++;
        }

        return numbers;
    }
}
