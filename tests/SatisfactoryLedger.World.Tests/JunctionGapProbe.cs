// PROBE for #221, throwaway: lives on the probe/rule-30-whole-network branch only.
// GAP_SNAPSHOT=<snapshot.json> GAP_FACTORIES=<factories.json> GAP_OUT=<report.md> dotnet test tests/SatisfactoryLedger.World.Tests --filter JunctionGapProbe
using System.Globalization;
using System.Text;
using System.Text.Json;

using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

public class JunctionGapProbe
{
    private sealed record Branch(BuildableId Start, double Top, List<PipePart> Pieces, List<string> LeadsTo, BuildableId? StopsAt, double HighestInput);

    [Fact]
    public void Lists()
    {
        string? path = Environment.GetEnvironmentVariable("GAP_SNAPSHOT");
        string? factoriesPath = Environment.GetEnvironmentVariable("GAP_FACTORIES");
        string? output = Environment.GetEnvironmentVariable("GAP_OUT");
        if (path is null || factoriesPath is null || output is null)
        {
            return;
        }

        SnapshotDocument snapshot = SnapshotDocument.FromJson(File.ReadAllText(path));
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(b => b.Id, StringComparer.Ordinal);
        Dictionary<string, string> factoryOf = new(StringComparer.Ordinal);
        foreach (JsonElement factory in JsonDocument.Parse(File.ReadAllText(factoriesPath)).RootElement.EnumerateArray())
        {
            foreach (JsonElement machine in factory.GetProperty("machines").EnumerateArray())
            {
                factoryOf.TryAdd(machine.GetProperty("id").GetString()!, factory.GetProperty("name").GetString()!);
            }
        }

        PipeLayout layout = SnapshotDesignRisks.LayoutOf(snapshot, byId);
        Dictionary<BuildableId, PipePart> parts = layout.Parts.ToDictionary(p => p.Id);
        Dictionary<BuildableId, double> tops = layout.Heights.ToDictionary(h => h.Id, h => h.TopMetres);
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        ILookup<BuildableId, PipeEnd> endsOn = layout.Ends.ToLookup(e => e.Pipe);
        HashSet<BuildableId> fed = [.. layout.Ends.Where(e => e.PutsIn).Select(e => e.Pipe)];

        HashSet<BuildableId> Side(BuildableId start, BuildableId avoid)
        {
            HashSet<BuildableId> seen = [avoid, start];
            Queue<BuildableId> queue = new([start]);
            while (queue.Count > 0)
            {
                BuildableId at = queue.Dequeue();
                foreach (BuildableId next in touching[at].Where(seen.Add))
                {
                    queue.Enqueue(next);
                }
            }

            seen.Remove(avoid);
            return seen;
        }

        string Name(BuildableId building)
        {
            string className = byId[building.Id].ClassName.Replace("Build_", string.Empty, StringComparison.Ordinal).Replace("_C", string.Empty, StringComparison.Ordinal);
            return factoryOf.TryGetValue(building.Id, out string? factory) ? $"{className} of {factory}" : className;
        }

        string Count(IEnumerable<string> names) => string.Join(", ", names.GroupBy(n => n).OrderByDescending(g => g.Count()).Select(g => g.Count() > 1 ? $"{g.Key} ×{g.Count()}" : g.Key));

        Branch BranchOf(BuildableId start, BuildableId junction)
        {
            HashSet<BuildableId> seen = [junction, start];
            List<PipePart> pieces = [];
            Queue<BuildableId> queue = new([start]);
            BuildableId? stopsAt = null;
            while (queue.Count > 0)
            {
                BuildableId at = queue.Dequeue();
                PipePart part = parts[at];
                pieces.Add(part);
                if (part.Kind != PipePartKind.Pipe)
                {
                    stopsAt ??= at;
                    continue;
                }

                foreach (BuildableId next in touching[at].Where(seen.Add))
                {
                    queue.Enqueue(next);
                }
            }

            HashSet<BuildableId> side = Side(start, junction);
            List<PipeEnd> inputsBeyond = [.. side.SelectMany(p => endsOn[p]).Where(e => !e.PutsIn)];
            List<string> leadsTo = [.. inputsBeyond.DistinctBy(e => e.Building).Select(e => Name(e.Building))];
            double highestInput = inputsBeyond.Where(e => e.EndMetres is not null).Select(e => e.EndMetres!.Value).DefaultIfEmpty(double.NaN).Max();
            return new Branch(start, pieces.Max(p => tops.GetValueOrDefault(p.Id, double.NegativeInfinity)), pieces, leadsTo, stopsAt, highestInput);
        }

        string M(double metres) => metres.ToString("0.0", CultureInfo.InvariantCulture);
        string Where(BuildableId id) => byId[id.Id].Position is { } p ? $"({M(p.X / 100)}, {M(p.Y / 100)}, {M(p.Z / 100)})" : "(no position)";

        List<(BuildableId Junction, double Gap, List<Branch> Leaving, List<string> Feeders, bool Fed)> found = [];
        int junctionsWithTwo = 0;
        List<(BuildableId Junction, double Crest, double Climb, Branch Branch)> crests = [];
        int unfedWide = 0;
        foreach (PipePart junction in layout.Parts.Where(p => p is { Kind: PipePartKind.Junction, CarriesGas: false }))
        {
            List<BuildableId> branches = [.. touching[junction.Id].Distinct()];
            IReadOnlySet<BuildableId> network = layout.Networks.First(n => n.Contains(junction.Id));
            bool isFed = network.Overlaps(fed);
            List<BuildableId> leaving = isFed ? [.. branches.Where(b => !Side(b, junction.Id).Overlaps(fed))] : branches;
            if (leaving.Count < 2)
            {
                continue;
            }

            List<Branch> walked = [.. leaving.Select(b => BranchOf(b, junction.Id))];
            if (isFed)
            {
                double at0 = tops.GetValueOrDefault(junction.Id, double.NaN);
                foreach (Branch b in walked.Where(b => !double.IsNaN(b.HighestInput)))
                {
                    double crest = b.Top - b.HighestInput;
                    double climb = b.Top - at0;
                    if (crest >= 1 && climb >= 1)
                    {
                        crests.Add((junction.Id, crest, climb, b));
                    }
                }
            }

            double gap = walked.Max(b => b.Top) - walked.Min(b => b.Top);
            if (isFed)
            {
                junctionsWithTwo++;
            }

            if (gap < 8)
            {
                continue;
            }

            if (!isFed)
            {
                unfedWide++;
                continue;
            }

            List<string> feeders = [.. branches.Except(leaving).SelectMany(b => Side(b, junction.Id)).SelectMany(p => endsOn[p]).Where(e => e.PutsIn).DistinctBy(e => e.Building).Select(e => Name(e.Building))];
            found.Add((junction.Id, gap, walked, feeders, isFed));
        }

        var report = new StringBuilder();
        report.AppendLine(CultureInfo.InvariantCulture, $"# Junctions with branches 8 m or more apart");
        report.AppendLine();
        report.AppendLine(CultureInfo.InvariantCulture, $"Liquid junctions on fed networks with two or more branches fluid leaves by: {junctionsWithTwo}. Of them, branches 8 m or more apart: **{found.Count}**; 10 m or more: {found.Count(f => f.Gap >= 10)}. On unconnected networks (every branch counted): {unfedWide}.");
        report.AppendLine();
        report.AppendLine("A branch runs from the junction through pipes to the first junction, pump, valve or buffer (included); its *top* is its highest point, in metres in the world. *Leads to* is every input beyond it.");
        int index = 0;
        foreach ((BuildableId junction, double gap, List<Branch> leaving, List<string> feeders, _) in found.OrderByDescending(f => f.Gap))
        {
            index++;
            report.AppendLine();
            double at = tops.GetValueOrDefault(junction, double.NaN);
            report.AppendLine(CultureInfo.InvariantCulture, $"## {index}. Junction at {Where(junction)}, gap {M(gap)} m");
            report.AppendLine();
            report.AppendLine(CultureInfo.InvariantCulture, $"Fed by: {(feeders.Count == 0 ? "nothing upstream" : Count(feeders))}.");
            foreach (Branch branch in leaving.OrderByDescending(b => b.Top))
            {
                string stop = branch.StopsAt is { } s ? $", ends at a {parts[s].Kind.ToString().ToLowerInvariant()}" + (parts[s].Kind == PipePartKind.Valve && parts[s].FlowLimit is { } limit ? $" (limit {limit})" : string.Empty) : string.Empty;
                report.AppendLine(CultureInfo.InvariantCulture, $"- top {M(branch.Top)} m ({M(branch.Top - at)} above the junction){stop}; leads to {(branch.LeadsTo.Count == 0 ? "no input" : Count(branch.LeadsTo))}");
            }
        }

        report.AppendLine();
        report.AppendLine("# Crests: a branch fluid leaves a fed junction by, climbing 1 m or more above the junction and above every input it leads to");
        report.AppendLine();
        report.AppendLine(CultureInfo.InvariantCulture, $"Branches: {crests.Count}; crest 4 m or more: {crests.Count(c => c.Crest >= 4)}; 8 m or more: {crests.Count(c => c.Crest >= 8)}.");
        report.AppendLine();
        report.AppendLine(CultureInfo.InvariantCulture, $"Climb 4 m or more: {crests.Count(c => c.Climb >= 4)}; 8 m or more: {crests.Count(c => c.Climb >= 8)}.");
        report.AppendLine();
        foreach ((BuildableId junction, double crest, double climb, Branch branch) in crests.OrderByDescending(c => c.Climb).Take(10))
        {
            string stop = branch.StopsAt is { } s2 ? $", ends at a {parts[s2].Kind.ToString().ToLowerInvariant()}" : string.Empty;
            report.AppendLine(CultureInfo.InvariantCulture, $"- junction at {Where(junction)}: climbs {M(climb)} m, crest {M(crest)} m above its highest input{stop}; leads to {Count(branch.LeadsTo)}");
        }

        File.WriteAllText(output, report.ToString());
    }
}
