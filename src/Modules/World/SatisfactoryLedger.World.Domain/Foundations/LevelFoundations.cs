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
        slabOf = NumberedFromTheLowestUp(PlacedAndJoined());
    }

    public IReadOnlyList<Slab> Slabs => slabs;

    public int? SlabOf(int piece) => slabOf[piece];

    public int? SlabAt(IEnumerable<Edge> edges) => MostShared.Of(
        edges.SelectMany(edge => nearby.Near(edge.Middle).Select(piece => (slabOf[piece], places[piece].SharedWith(edge), edge.IsCorner))));

    private JoinedPieces PlacedAndJoined()
    {
        var joined = new JoinedPieces(faces.Count);
        foreach (int piece in faces.Level)
        {
            places[piece] = faces[piece].Place();
            foreach (int other in nearby.Near(places[piece].Middle))
            {
                if (places[piece].CanTouch(places[other]) && joined.GroupOf(piece) != joined.GroupOf(other) && ShareAnEdge(piece, other))
                {
                    joined.Join(piece, other);
                }
            }

            nearby.Add(piece, places[piece].Middle);
        }

        return joined;
    }

    private bool ShareAnEdge(int one, int other) =>
        HasASideAlong(one, other) || HasASideAlong(other, one);

    private bool HasASideAlong(int one, int other)
    {
        LevelPlace place = places[other];
        double height = place.Middle.Z;
        foreach (Edge side in faces[one].Sides)
        {
            if (place.SharedWith(new Edge(side.From with { Z = height }, side.To with { Z = height })) >= Tolerance.ShortestSharedEdge)
            {
                return true;
            }
        }

        return false;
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
