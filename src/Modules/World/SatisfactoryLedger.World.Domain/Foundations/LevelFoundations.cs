namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class LevelFoundations
{
    private readonly TopFaces faces;

    private readonly LevelPlace[] places;

    private readonly PlacesNearby nearby;

    private readonly int?[] slabOf;

    private readonly List<Slab> slabs = [];

    public LevelFoundations(TopFaces faces)
    {
        this.faces = faces;
        places = new LevelPlace[faces.Count];
        nearby = faces.NoPlacesYet();
        foreach (int piece in faces.Level)
        {
            places[piece] = faces[piece].Place();
            nearby.Add(piece, places[piece].Middle);
        }

        slabOf = NumberedFromTheLowestUp(Joined());
    }

    public IReadOnlyList<Slab> Slabs => slabs;

    public int? SlabOf(int piece) => slabOf[piece];

    public int? SlabAt(IEnumerable<Edge> edges) => MostShared.Of(
        edges.SelectMany(edge => nearby.Near(edge.Middle).Select(piece => (slabOf[piece], places[piece].SharedWith(edge), edge.IsCorner))));

    private JoinedPieces Joined()
    {
        var joined = new JoinedPieces(faces.Count);
        foreach (int piece in faces.Level)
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
        return faces[one].Sides.Any(side =>
            place.SharedWith(new Edge(side.From with { Z = height }, side.To with { Z = height })) >= Tolerance.ShortestSharedEdge);
    }

    private int?[] NumberedFromTheLowestUp(JoinedPieces joined)
    {
        var numbers = new int?[faces.Count];
        foreach (((double top, _, _), IGrouping<int, int> slab) in faces.Level
            .GroupBy(joined.GroupOf)
            .Select(slab => (Lowest: slab.Min(piece => (places[piece].Middle.Z, places[piece].Middle.X, places[piece].Middle.Y)), slab))
            .OrderBy(slab => slab.Lowest))
        {
            foreach (int piece in slab)
            {
                numbers[piece] = slabs.Count;
            }

            slabs.Add(new Slab(top, [.. slab.Select(piece => faces[piece].AsPartOfASlab())]));
        }

        return numbers;
    }
}
