namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class RampsInARow
{
    private readonly TopFaces faces;

    private readonly ILookup<int, RampBeside> below;

    private readonly ILookup<int, RampBeside> above;

    private readonly IReadOnlyList<IReadOnlyList<int>> flights;

    public RampsInARow(TopFaces faces)
    {
        this.faces = faces;
        PlacesNearby heads = faces.NoPlacesYet();
        foreach (int ramp in faces.Sloping)
        {
            foreach (Edge head in faces[ramp].Head)
            {
                heads.Add(ramp, head.Middle);
            }
        }

        List<(int Upper, int Lower, double Shared)> joins = [.. faces.Sloping.SelectMany(ramp => faces[ramp].Foot.SelectMany(foot => heads.Near(foot.Middle).Distinct()
            .Where(lower => lower != ramp)
            .Select(lower => (Upper: ramp, Lower: lower, Shared: SharedBy(foot, faces[lower].Head)))
            .Where(join => join.Shared >= Tolerance.ShortestSharedEdge)))];
        below = joins.ToLookup(join => join.Upper, join => new RampBeside(join.Lower, join.Shared));
        above = joins.ToLookup(join => join.Lower, join => new RampBeside(join.Upper, join.Shared));
        flights = FlightsOf(joins);
    }

    public void GiveSlabs(LevelFoundations level, int?[] slabs)
    {
        foreach (IReadOnlyList<int> flight in flights)
        {
            if (!Spread(flight, slabs, ramp => below[ramp].Any() ? null : level.SlabAt(faces[ramp].Foot), towardsTheEnd: below, awayFromIt: above))
            {
                Spread(flight, slabs, ramp => above[ramp].Any() ? null : level.SlabAt(faces[ramp].Head), towardsTheEnd: above, awayFromIt: below);
            }
        }
    }

    private IReadOnlyList<IReadOnlyList<int>> FlightsOf(List<(int Upper, int Lower, double Shared)> joins)
    {
        var joined = new JoinedPieces(faces.Count);
        foreach ((int upper, int lower, _) in joins)
        {
            joined.Join(upper, lower);
        }

        return [.. faces.Sloping.GroupBy(joined.GroupOf).Select(flight => flight.ToList())];
    }

    private static bool Spread(
        IReadOnlyList<int> flight, int?[] slabs, Func<int, int?> atTheEnd, ILookup<int, RampBeside> towardsTheEnd, ILookup<int, RampBeside> awayFromIt)
    {
        List<int> without = [.. flight];

        bool Give(Func<int, int?> slabOf)
        {
            List<(int Ramp, int? Slab)> found = [.. without.Select(ramp => (ramp, slabOf(ramp)))];
            foreach ((int ramp, int? slab) in found)
            {
                slabs[ramp] = slab;
            }

            return without.RemoveAll(ramp => slabs[ramp] is not null) > 0;
        }

        int? SlabBeside(ILookup<int, RampBeside> beside, int ramp) =>
            MostShared.Of(beside[ramp].Select(next => (slabs[next.Ramp], next.Shared, AtACorner: false)));

        bool found = Give(atTheEnd);
        bool goesOn = found;
        while (goesOn)
        {
            goesOn = Give(ramp => SlabBeside(towardsTheEnd, ramp)) || Give(ramp => SlabBeside(awayFromIt, ramp));
        }

        return found;
    }

    private static double SharedBy(Edge foot, IReadOnlyList<Edge> heads) => heads.Max(head => head.Place().SharedWith(foot));

    private readonly record struct RampBeside(int Ramp, double Shared);
}
