// PROBE for #222 (copied from JunctionGapProbe), throwaway: lives on the probe/rule-30-whole-network branch only.
// HEAP_SNAPSHOT=<snapshot.json> HEAP_FACTORIES=<factories.json> HEAP_OUT=<report.md> dotnet test tests/SatisfactoryLedger.World.Tests --filter HeapProbe
using System.Globalization;
using System.Text;
using System.Text.Json;

using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

public class HeapProbe
{
    private sealed record Branch(BuildableId Start, double Top, List<PipePart> Pieces, List<string> LeadsTo, BuildableId? StopsAt, double HighestInput);

    [Fact]
    public void Lists()
    {
        string? path = Environment.GetEnvironmentVariable("HEAP_SNAPSHOT");
        string? factoriesPath = Environment.GetEnvironmentVariable("HEAP_FACTORIES");
        string? output = Environment.GetEnvironmentVariable("HEAP_OUT");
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

        double LowestWayToAnInput(BuildableId start, BuildableId junction)
        {
            HashSet<BuildableId> side = Side(start, junction);
            Dictionary<BuildableId, double> best = new() { [start] = tops.GetValueOrDefault(start, double.NegativeInfinity) };
            PriorityQueue<BuildableId, double> queue = new();
            queue.Enqueue(start, best[start]);
            double lowest = double.NaN;
            while (queue.Count > 0)
            {
                BuildableId at = queue.Dequeue();
                double height = best[at];

                if (endsOn[at].Any(e => !e.PutsIn))
                {
                    lowest = double.IsNaN(lowest) ? height : Math.Min(lowest, height);
                }

                foreach (BuildableId next in touching[at].Where(side.Contains))
                {
                    double h = Math.Max(height, tops.GetValueOrDefault(next, double.NegativeInfinity));
                    if (!best.TryGetValue(next, out double known) || h < known)
                    {
                        best[next] = h;
                        queue.Enqueue(next, h);
                    }
                }
            }

            return lowest;
        }

        string Rel(BuildableId j) => Where(j);
        double[] thresholds = [1, 2, 3, 4, 6, 8];
        List<(BuildableId Junction, double Climb, double Drop, double SiblingClimb, Branch Branch)> heaps = [];
        foreach (PipePart junction in layout.Parts.Where(p => p is { Kind: PipePartKind.Junction, CarriesGas: false }))
        {
            List<BuildableId> branches = [.. touching[junction.Id].Distinct()];
            IReadOnlySet<BuildableId> network = layout.Networks.First(n => n.Contains(junction.Id));
            if (!network.Overlaps(fed))
            {
                continue;
            }

            List<BuildableId> leaving = [.. branches.Where(b => !Side(b, junction.Id).Overlaps(fed))];
            List<Branch> withInputs = [.. leaving.Select(b => BranchOf(b, junction.Id)).Where(b => !double.IsNaN(b.HighestInput))];
            if (withInputs.Count < 2)
            {
                continue;
            }

            double at0 = tops.GetValueOrDefault(junction.Id, double.NaN);
            foreach (Branch b in withInputs)
            {
                double climb = b.Top - at0;
                double drop = b.Top - b.HighestInput;
                double sibling = withInputs.Where(o => o != b).Min(o => LowestWayToAnInput(o.Start, junction.Id) - at0);
                if (climb >= 1 && drop >= 1)
                {
                    heaps.Add((junction.Id, climb, drop, sibling, b));
                }
            }
        }

        var report = new StringBuilder();
        report.AppendLine("# Heaps: a branch fluid leaves a fed junction by, climbing above the junction and coming back down 1 m or more to its highest input, beside a sibling branch to inputs that climbs less");
        report.AppendLine();
        report.AppendLine("| Threshold | Branches (sibling climbs < threshold) | Junctions | Without the sibling rule |");
        report.AppendLine("|---|---|---|---|");
        foreach (double gap in new double[] { 1, 2 })
        {
            var b = heaps.Where(h => h.Climb < 8 && h.Climb - h.SiblingClimb >= gap).ToList();
            var a = heaps.Where(h => h.Climb >= 8 && h.Climb - h.SiblingClimb >= gap).ToList();
            report.AppendLine(CultureInfo.InvariantCulture, $"| under 8 m, other branch's lowest way {gap} m+ lower | {b.Count} | {b.Select(h => h.Junction).Distinct().Count()} | 8 m or more: {a.Count} |");
        }

        foreach (double t in new double[] { 1 })
        {
            report.AppendLine();
            report.AppendLine(CultureInfo.InvariantCulture, $"## Under 8 m, other branch {t} m+ lower, by what the heap leads to");
            report.AppendLine();
            var hits = heaps.Where(h => h.Climb < 8 && h.Climb - h.SiblingClimb >= t).ToList();
            foreach (var g in hits.SelectMany(h => h.Branch.LeadsTo).GroupBy(n => n.Contains(" of ", StringComparison.Ordinal) ? n[(n.IndexOf(" of ", StringComparison.Ordinal) + 4)..] : "(no factory)").OrderByDescending(g => g.Count()))
            {
                report.AppendLine(CultureInfo.InvariantCulture, $"- {g.Key}: {g.Count()} inputs");
            }

            report.AppendLine();
            foreach (var h in hits.OrderByDescending(h => h.Climb).Take(12))
            {
                report.AppendLine(CultureInfo.InvariantCulture, $"- junction at {Rel(h.Junction)}: climbs {M(h.Climb)} m, down {M(h.Drop)} m to its highest input, other branch reaches an input over {M(h.SiblingClimb)} m; leads to {Count(h.Branch.LeadsTo)}");
            }
        }

        File.WriteAllText(output, report.ToString());
    }
}
