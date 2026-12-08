// PROBE for #224, throwaway: lives on the probe/rule-30-whole-network branch only.
// OF_SAVE=<save.sav> OF_OUT=<report.md> dotnet test tests/SatisfactoryLedger.World.Tests --filter OverflowProbe
using System.Globalization;
using System.Text;

using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.SaveFile;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

public class OverflowProbe
{
    [Fact]
    public void Reads()
    {
        string? save = Environment.GetEnvironmentVariable("OF_SAVE");
        string? output = Environment.GetEnvironmentVariable("OF_OUT");
        if (save is null || output is null)
        {
            return;
        }

        SavedWorld saved;
        using (FileStream file = File.OpenRead(save))
        {
            saved = SaveFileReader.Read(file);
        }

        SnapshotDocument snapshot = SnapshotDocument.FromJson(SnapshotDocument.Create(saved, PipeTestWorld.Catalog).ToJson());
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(b => b.Id, StringComparer.Ordinal);
        PipeLayout layout = SnapshotDesignRisks.LayoutOf(snapshot, byId);
        Dictionary<BuildableId, PipePart> parts = layout.Parts.ToDictionary(p => p.Id);
        Dictionary<BuildableId, double> tops = layout.Heights.ToDictionary(h => h.Id, h => h.TopMetres);
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);
        ILookup<BuildableId, PipeEnd> endsOn = layout.Ends.ToLookup(e => e.Pipe);
        DesignRisksResponse risks = SnapshotDesignRisks.For(snapshot);

        string M(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        string D(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        string Short(string className) => className.Replace("Build_", string.Empty, StringComparison.Ordinal).Replace("_C", string.Empty, StringComparison.Ordinal);
        double Distance(PositionDocument p, SavedPosition s) => Math.Sqrt(Math.Pow(p.X - s.X, 2) + Math.Pow(p.Y - s.Y, 2) + Math.Pow(p.Z - s.Z, 2)) / 100;
        IEnumerable<PositionDocument> Points(BuildableId id) =>
            byId[id.Id].Curve is { Count: > 0 } curve ? curve.Select(c => c.Location) : byId[id.Id].Position is { } at ? [at] : [];
        string Stock(IReadOnlyDictionary<string, decimal>? contents) =>
            contents is null || contents.Count == 0 ? "empty" : string.Join(", ", contents.Select(c => $"{Short(c.Key).Replace("Desc_", string.Empty, StringComparison.Ordinal)} {D(c.Value / 1000)} m³"));

        var report = new StringBuilder();
        report.AppendLine(CultureInfo.InvariantCulture, $"# {Path.GetFileName(save)}, saved {saved.Info.SavedAtUtc:yyyy-MM-dd HH:mm} UTC");
        foreach (SavedSign sign in saved.Signs.Where(s => s.Text.StartsWith("OF", StringComparison.OrdinalIgnoreCase) || s.Text.Contains("VOP", StringComparison.OrdinalIgnoreCase)).OrderBy(s => s.Text, StringComparer.Ordinal))
        {
            report.AppendLine();
            report.AppendLine(CultureInfo.InvariantCulture, $"## {sign.Text}");
            List<IReadOnlySet<BuildableId>> near = [.. layout.Networks.Where(n => n.SelectMany(Points).Any(p => Distance(p, sign.Position) <= 25))];
            if (near.Count == 0)
            {
                report.AppendLine("No pipe network within 25 m.");
                continue;
            }

            foreach (IReadOnlySet<BuildableId> network in near)
            {
                report.AppendLine();
                List<PipeEnd> ends = [.. layout.Ends.Where(e => network.Contains(e.Pipe))];
                report.AppendLine(CultureInfo.InvariantCulture, $"Network of {network.Count} pieces, {ends.Count(e => e.PutsIn)} feeding ends, {ends.Count(e => !e.PutsIn)} taking ends.");
                foreach (PipePart junction in network.Select(id => parts[id]).Where(p => p.Kind == PipePartKind.Junction))
                {
                    double at = tops.GetValueOrDefault(junction.Id, double.NaN);
                    report.AppendLine(CultureInfo.InvariantCulture, $"- junction at {M(at)} m:");
                    foreach (BuildableId branch in touching[junction.Id].Distinct())
                    {
                        HashSet<BuildableId> seen = [junction.Id, branch];
                        Queue<BuildableId> queue = new([branch]);
                        List<BuildableId> side = [];
                        while (queue.Count > 0)
                        {
                            BuildableId here = queue.Dequeue();
                            side.Add(here);
                            foreach (BuildableId next in touching[here].Where(seen.Add))
                            {
                                queue.Enqueue(next);
                            }
                        }

                        double top = side.Max(id => tops.GetValueOrDefault(id, double.NegativeInfinity));
                        List<PipeEnd> beyond = [.. side.SelectMany(id => endsOn[id])];
                        string what = string.Join("; ", beyond.Select(e =>
                        {
                            BuildableDocument b = byId[e.Building.Id];
                            string stock = e.PutsIn ? $"out: {Stock(b.OutputContents)}" : $"in: {Stock(b.InputContents)}";
                            return $"{(e.PutsIn ? "from" : "to")} {Short(b.ClassName)} {b.Recipe?.Replace("Recipe_", string.Empty, StringComparison.Ordinal).Replace("_C", string.Empty, StringComparison.Ordinal)} at {D(b.ClockPercent ?? 100)} %, end {M(e.EndMetres ?? double.NaN)} m, {stock}";
                        }));
                        decimal fill = side.Select(id => byId[id.Id].Contents?.Values.Sum() ?? 0).Sum() / 1000;
                        string pieces = string.Join(", ", side.Select(id => parts[id].Kind).Where(k => k != PipePartKind.Pipe).GroupBy(k => k).Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}"));
                        report.AppendLine(CultureInfo.InvariantCulture, $"  - branch: top {M(top)} m ({M(top - at)} above the junction), {side.Count} pieces{(pieces.Length > 0 ? $" ({pieces})" : string.Empty)}, holding {D(fill)} m³; {what}");
                    }
                }

                foreach (DesignRiskResponse risk in risks.Risks.Where(r => network.Any(id => id.Id == r.Piece)))
                {
                    report.AppendLine(CultureInfo.InvariantCulture, $"- design risk: {risk.Kind} on {Short(byId[risk.Piece].ClassName)} ({string.Join(", ", risk.Numbers.Select(n => $"{n.Name} {n.Value} {n.Unit}"))})");
                }
            }
        }

        File.WriteAllText(output, report.ToString());
    }
}
