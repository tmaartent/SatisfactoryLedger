namespace SatisfactoryLedger.World.Domain.Foundations;

internal sealed class RampsInARow
{
    private readonly TopFace?[] faces;

    private readonly IReadOnlyList<int> ramps;

    private readonly ILookup<int, RampBelow> below;

    private readonly ILookup<int, RampBelow> above;

    public RampsInARow(TopFace?[] faces, double widestPiece)
    {
        this.faces = faces;
        ramps = [.. Enumerable.Range(0, faces.Length).Where(piece => faces[piece] is { IsLevel: false })];
        var heads = new PlacesNearby(widestPiece);
        foreach (int ramp in ramps)
        {
            foreach (Edge head in faces[ramp]!.Head)
            {
                heads.Add(ramp, head.Middle);
            }
        }

        List<RampBelow> joins = [.. ramps.SelectMany(ramp => faces[ramp]!.Foot.SelectMany(foot => heads.Near(foot.Middle).Distinct()
            .Where(lower => lower != ramp)
            .Select(lower => new RampBelow(ramp, lower, SharedBy(foot, faces[lower]!.Head)))
            .Where(join => join.Shared >= Tolerance.ShortestSharedEdge)))];
        below = joins.ToLookup(join => join.Upper);
        above = joins.ToLookup(join => join.Lower);
    }

    public void GiveSlabs(LevelFoundations level, int?[] slabs)
    {
        Spread(slabs, ramp => below[ramp].Any() ? null : level.SlabAt(faces[ramp]!.Foot), ramp => below[ramp].Select(join => (join.Lower, join.Shared)));
        Spread(slabs, ramp => above[ramp].Any() ? null : level.SlabAt(faces[ramp]!.Head), ramp => above[ramp].Select(join => (join.Upper, join.Shared)));
    }

    private void Spread(int?[] slabs, Func<int, int?> atTheEnd, Func<int, IEnumerable<(int Ramp, double Shared)>> nextTowardsTheEnd)
    {
        List<int> without = [.. ramps.Where(ramp => slabs[ramp] is null)];
        List<(int Ramp, int? Slab)> found = [.. without.Select(ramp => (ramp, atTheEnd(ramp)))];
        while (found.Exists(ramp => ramp.Slab is not null))
        {
            foreach ((int ramp, int? slab) in found)
            {
                slabs[ramp] = slab;
            }

            without.RemoveAll(ramp => slabs[ramp] is not null);
            found = [.. without.Select(ramp => (ramp, MostShared.Of(nextTowardsTheEnd(ramp).Select(next => (slabs[next.Ramp], next.Shared, AtACorner: false)))))];
        }
    }

    private static double SharedBy(Edge foot, IReadOnlyList<Edge> heads) => heads.Max(head => head.Place().SharedWith(foot));

    private sealed record RampBelow(int Upper, int Lower, double Shared);
}
