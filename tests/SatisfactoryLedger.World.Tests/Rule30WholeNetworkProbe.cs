// PROBE for #219, throwaway: lives on the probe/rule-30-whole-network branch only.
// RULE30_SNAPSHOT=<snapshot.json> RULE30_OUT=<report.md> dotnet test tests/SatisfactoryLedger.World.Tests --filter Rule30WholeNetworkProbe
using System.Globalization;
using System.Text;

using SatisfactoryLedger.World.DesignRisks;
using SatisfactoryLedger.World.Domain;
using SatisfactoryLedger.World.Domain.Pipes;
using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Tests;

public class Rule30WholeNetworkProbe
{
    private const double Dip = 1;

    private enum Stretch
    {
        OwnPipe,
        ToTheFirstJunction,
        ToAPumpOrBuffer,
        ToAPump,
        ToTheFeeders,
        ValleyToTheFirstJunction,
        ValleyToAPumpOrBuffer,
        ValleyToTheFeeders,
        FeedLineBetweenInputs,
        FeedLineOnOneFloor,
    }

    private sealed record Hit(BuildableId Input, BuildableId Machine, BuildableId Piece, double Dip, int StepsFromInput, bool PastAJunction, bool PastAPump, bool PastABuffer);

    [Fact]
    public void Counts()
    {
        string? path = Environment.GetEnvironmentVariable("RULE30_SNAPSHOT");
        string? output = Environment.GetEnvironmentVariable("RULE30_OUT");
        if (path is null || output is null)
        {
            return;
        }

        SnapshotDocument snapshot = SnapshotDocument.FromJson(File.ReadAllText(path));
        Dictionary<string, BuildableDocument> byId = snapshot.Buildables.ToDictionary(b => b.Id, StringComparer.Ordinal);
        PipeLayout layout = SnapshotDesignRisks.LayoutOf(snapshot, byId);
        Dictionary<BuildableId, PipePart> parts = layout.Parts.ToDictionary(p => p.Id);
        Dictionary<BuildableId, double> tops = layout.Heights.ToDictionary(h => h.Id, h => h.TopMetres);
        double High(PipePart part) => tops.GetValueOrDefault(part.Id, part.BottomMetres ?? double.NaN);
        Dictionary<BuildableId, double> feederEnds = layout.Ends.Where(e => e.PutsIn && e.EndMetres is not null)
            .GroupBy(e => e.Pipe).ToDictionary(g => g.Key, g => g.Max(e => e.EndMetres!.Value));
        ILookup<BuildableId, BuildableId> touching = layout.Links
            .SelectMany(link => new[] { (From: link.A, To: link.B), (From: link.B, To: link.A) })
            .ToLookup(link => link.From, link => link.To);

        Dictionary<Stretch, List<Hit>> hits = Enum.GetValues<Stretch>().ToDictionary(s => s, _ => new List<Hit>());
        int inputs = 0;
        int networksWithInputs = 0;
        int withLoops = 0;
        foreach (IReadOnlySet<BuildableId> network in layout.Networks)
        {
            List<PipeEnd> ends = [.. layout.Ends.Where(end => network.Contains(end.Pipe))];
            HashSet<BuildableId> feeders = [.. ends.Where(end => end.PutsIn).Select(end => end.Pipe)];
            List<PipeEnd> taking = [.. ends.Where(end => !end.PutsIn && !end.IsStation && end.EndMetres is not null && parts.TryGetValue(end.Pipe, out PipePart? p) && !p.CarriesGas)];
            if (taking.Count == 0 || feeders.Count == 0)
            {
                continue;
            }

            networksWithInputs++;
            if (layout.Links.Count(link => network.Contains(link.A)) != network.Count - 1)
            {
                withLoops++;
            }

            foreach (PipeEnd input in taking)
            {
                inputs++;
                double end = input.EndMetres!.Value;
                Dictionary<BuildableId, BuildableId?> parent = new() { [input.Pipe] = null };
                Queue<BuildableId> queue = new([input.Pipe]);
                while (queue.Count > 0)
                {
                    BuildableId at = queue.Dequeue();
                    foreach (BuildableId next in touching[at])
                    {
                        if (parent.TryAdd(next, at))
                        {
                            queue.Enqueue(next);
                        }
                    }
                }

                Dictionary<Stretch, Hit?> worst = Enum.GetValues<Stretch>().ToDictionary(s => s, _ => (Hit?)null);
                foreach (BuildableId feeder in feeders.Where(parent.ContainsKey))
                {
                    List<BuildableId> route = [];
                    for (BuildableId? at = feeder; at is { } id; at = parent[id])
                    {
                        route.Add(id);
                    }

                    route.Reverse();
                    // Valleys: walking from the feeder towards the input, the highest point passed since the feeder or the last pump or buffer.
                    double[] upstream = new double[route.Count];
                    double passed = feederEnds.GetValueOrDefault(feeder, double.NegativeInfinity);
                    for (int back = route.Count - 1; back >= 0; back--)
                    {
                        upstream[back] = passed;
                        PipePart here = parts[route[back]];
                        passed = here.Kind is PipePartKind.Pump or PipePartKind.Buffer ? High(here) : Math.Max(passed, double.IsNaN(High(here)) ? passed : High(here));
                    }

                    bool pastJunction = false, pastPump = false, pastBuffer = false;
                    for (int step = 0; step < route.Count; step++)
                    {
                        PipePart part = parts[route[step]];
                        if (step > 0)
                        {
                            PipePart before = parts[route[step - 1]];
                            pastJunction |= before.Kind == PipePartKind.Junction;
                            pastPump |= before.Kind == PipePartKind.Pump;
                            pastBuffer |= before.Kind == PipePartKind.Buffer;
                        }

                        if (part is not { IsSegment: true, BottomMetres: { } bottom })
                        {
                            continue;
                        }

                        double valley = Math.Min(end, upstream[step]) - bottom;
                        if (valley > Dip)
                        {
                            var deep = new Hit(input.Pipe, input.Building, part.Id, valley, step, pastJunction, pastPump, pastBuffer);
                            foreach ((Stretch stretch, bool within) in new[]
                            {
                                (Stretch.ValleyToTheFirstJunction, !pastJunction && part.Kind != PipePartKind.Junction),
                                (Stretch.ValleyToAPumpOrBuffer, !pastPump && !pastBuffer),
                                (Stretch.ValleyToTheFeeders, true),
                            })
                            {
                                if (within && (worst[stretch] is null || worst[stretch]!.Dip < deep.Dip))
                                {
                                    worst[stretch] = deep;
                                }
                            }
                        }

                        if (end - bottom <= Dip)
                        {
                            continue;
                        }

                        var hit = new Hit(input.Pipe, input.Building, part.Id, end - bottom, step, pastJunction, pastPump, pastBuffer);
                        foreach (Stretch stretch in Enum.GetValues<Stretch>().Where(s => !s.ToString().StartsWith("Valley", StringComparison.Ordinal) && s != Stretch.FeedLineBetweenInputs && s != Stretch.FeedLineOnOneFloor))
                        {
                            bool within = stretch switch
                            {
                                Stretch.OwnPipe => step == 0,
                                Stretch.ToTheFirstJunction => !pastJunction && part.Kind != PipePartKind.Junction,
                                Stretch.ToAPumpOrBuffer => !pastPump && !pastBuffer,
                                Stretch.ToAPump => !pastPump,
                                _ => true,
                            };
                            if (within && (worst[stretch] is null || worst[stretch]!.Dip < hit.Dip))
                            {
                                worst[stretch] = hit;
                            }
                        }
                    }
                }

                // The feed line: the pieces on a route from this input to another input of the same network.
                foreach (PipeEnd other in taking.Where(o => o.Pipe != input.Pipe && parent.ContainsKey(o.Pipe)))
                {
                    int step = 0;
                    bool pastJunction = false;
                    for (BuildableId? at = other.Pipe; at is { } id; at = parent[id])
                    {
                        PipePart part = parts[id];
                        if (part is { IsSegment: true, BottomMetres: { } bottom } && end - bottom > Dip
                            && (worst[Stretch.FeedLineBetweenInputs] is null || worst[Stretch.FeedLineBetweenInputs]!.Dip < end - bottom))
                        {
                            worst[Stretch.FeedLineBetweenInputs] = new Hit(input.Pipe, input.Building, id, end - bottom, step, pastJunction, false, false);
                        }

                        if (Math.Abs(other.EndMetres!.Value - end) <= Dip && part is { IsSegment: true, BottomMetres: { } low } && end - low > Dip
                            && (worst[Stretch.FeedLineOnOneFloor] is null || worst[Stretch.FeedLineOnOneFloor]!.Dip < end - low))
                        {
                            worst[Stretch.FeedLineOnOneFloor] = new Hit(input.Pipe, input.Building, id, end - low, step, pastJunction, false, false);
                        }

                        pastJunction |= part.Kind == PipePartKind.Junction;
                        step++;
                    }
                }

                foreach ((Stretch stretch, Hit? hit) in worst)
                {
                    if (hit is not null)
                    {
                        hits[stretch].Add(hit);
                    }
                }
            }
        }

        var report = new StringBuilder();
        string M(double metres) => metres.ToString("0.0", CultureInfo.InvariantCulture);
        string Where(BuildableId id) => byId[id.Id].Position is { } p
            ? $"({M(p.X / 100)}, {M(p.Y / 100)}, {M(p.Z / 100)})"
            : "(no position)";
        report.AppendLine(CultureInfo.InvariantCulture, $"{layout.Networks.Count} networks; {networksWithInputs} fed ones with a machine taking a liquid, {withLoops} of them with a loop; {inputs} machine inputs on liquid pipes.");
        report.AppendLine();
        report.AppendLine("| Stretch checked | Inputs hit | Dip pieces | Dip 1–2 m | 2–5 m | 5 m+ |");
        report.AppendLine("|---|---|---|---|---|---|");
        foreach ((Stretch stretch, List<Hit> list) in hits)
        {
            report.AppendLine(CultureInfo.InvariantCulture,
                $"| {stretch} | {list.Count} | {list.Select(h => h.Piece).Distinct().Count()} | {list.Count(h => h.Dip <= 2)} | {list.Count(h => h.Dip is > 2 and <= 5)} | {list.Count(h => h.Dip > 5)} |");
        }

        foreach ((Stretch stretch, List<Hit> list) in hits)
        {
            report.AppendLine();
            report.AppendLine(CultureInfo.InvariantCulture, $"## {stretch}: samples, deepest first");
            report.AppendLine();
            foreach (Hit hit in list.OrderByDescending(h => h.Dip).Take(8))
            {
                string past = (hit.PastAJunction ? ", past a junction" : string.Empty)
                    + (hit.PastAPump ? ", past a pump" : string.Empty)
                    + (hit.PastABuffer ? ", past a buffer" : string.Empty);
                report.AppendLine(CultureInfo.InvariantCulture,
                    $"- {byId[hit.Machine.Id].ClassName} at {Where(hit.Machine)}: dips {M(hit.Dip)} m at {Where(hit.Piece)}, {hit.StepsFromInput} pieces back{past}");
            }
        }

        foreach (Stretch stretch in new[] { Stretch.ValleyToAPumpOrBuffer, Stretch.ValleyToTheFeeders, Stretch.FeedLineBetweenInputs, Stretch.FeedLineOnOneFloor })
        {
            report.AppendLine();
            report.AppendLine(CultureInfo.InvariantCulture, $"## {stretch}: every valley piece");
            report.AppendLine();
            foreach (IGrouping<BuildableId, Hit> piece in hits[stretch].GroupBy(h => h.Piece).OrderByDescending(g => g.Max(h => h.Dip)))
            {
                string machines = string.Join(", ", piece.GroupBy(h => byId[h.Machine.Id].ClassName).Select(g => $"{g.Key.Replace("Build_", string.Empty, StringComparison.Ordinal).Replace("_C", string.Empty, StringComparison.Ordinal)} ×{g.Count()}"));
                string past = piece.Any(h => h.PastAPump) ? ", before a pump" : string.Empty;
                report.AppendLine(CultureInfo.InvariantCulture, $"- {Where(piece.Key)}: up to {M(piece.Max(h => h.Dip))} m deep, {piece.Count()} inputs ({machines}){past}");
            }
        }

        File.WriteAllText(output, report.ToString());
    }
}
