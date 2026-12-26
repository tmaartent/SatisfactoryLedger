using ModelContextProtocol;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class DesignRiskFamilies(IEnumerable<IDesignRiskFamily> families)
{
    private const string Ready = "ready";

    private readonly IReadOnlyList<IDesignRiskFamily> _families = [.. families];

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(TrainResponse train, RailsResponse rails) => [.. Ranked(TrainRisks.Of(rails, train.Risks))];

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(VehicleResponse vehicle, VehiclesResponse vehicles, GameData game) =>
        [.. Ranked(VehicleRisks.Of(vehicles, vehicle.Risks, game))];

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(PortRisksResponse port, DronesResponse drones) =>
        [.. Ranked(DroneRisks.Of(drones, [.. port.RiskIndexes, .. drones.BasedAt(port.Port).Concat(drones.FlyingInto(port.Port)).SelectMany(drone => drone.RiskIndexes)]))];

    public async Task<DesignRisksSummary> SummaryAsync(string snapshotId, CancellationToken cancellationToken)
    {
        List<DesignRiskFamilySummary> summaries = [];
        foreach (IDesignRiskFamily family in _families)
        {
            summaries.Add(await family.ReadAsync(snapshotId, cancellationToken) switch
            {
                WorkedOut<FamilyRisks>.Ready ready => SummaryOf(family.Name, ready.Answer),
                WorkedOut<FamilyRisks>.Failed failed => new DesignRiskFamilySummary(family.Name, "failed", Reason: failed.Reason),
                _ => new DesignRiskFamilySummary(family.Name, "pending", Reason: "Still being worked out: ask again in a little while."),
            });
        }

        return new DesignRisksSummary(snapshotId, summaries.Sum(summary => summary.Total ?? 0), summaries);
    }

    public async Task<DesignRisksInBrief> InBriefAsync(string snapshotId, CancellationToken cancellationToken)
    {
        DesignRisksSummary summary = await SummaryAsync(snapshotId, cancellationToken);
        string[] notReady = [.. summary.Families.Where(family => family.Status != Ready).Select(family => family.Family)];
        return new DesignRisksInBrief(
            summary.Total,
            "Design risks are not findings: they say what will fail by design. Call get_design_risks_summary for them by family and kind."
            + (notReady.Length == 0 ? "" : $" Not counted yet: the {Wording.List(notReady)} risks."));
    }

    public async Task<DesignRisksPage> ListAsync(
        string snapshotId, string family, string? kind, bool includeUnused, int limit, CancellationToken cancellationToken)
    {
        IDesignRiskFamily named = _families.FirstOrDefault(candidate => candidate.Name == family)
            ?? throw new McpException($"There's no family of design risk called \"{family}\": ask for {Names(_families.Select(f => f.Name))}.");
        FamilyRisks risks = (await named.ReadAsync(snapshotId, cancellationToken)).OrThrow($"{family} risks");
        if (kind is not null && risks.Kinds.All(candidate => candidate.Kind != kind))
        {
            throw new McpException($"There's no kind of {family} risk called \"{kind}\": ask for {Names(risks.Kinds.Select(k => k.Kind))}, or leave it out.");
        }

        List<DesignRiskAnswer> chosen = [.. Ranked(risks).Where(risk => (kind is null || risk.Kind == kind) && (includeUnused || risk.Unused != true))];
        return new DesignRisksPage(family, kind, chosen.Count, [.. chosen.Take(Math.Max(1, limit))]);
    }

    private static DesignRiskFamilySummary SummaryOf(string family, FamilyRisks risks)
    {
        List<DesignRiskAnswer> counted = [.. risks.Risks.Where(risk => risk.Unused != true)];
        int unused = risks.Risks.Count - counted.Count;
        return new DesignRiskFamilySummary(
            family,
            Ready,
            Total: counted.Count,
            UnusedLeftOut: unused == 0 ? null : unused,
            NotCheckedBecause: risks.NotCheckedBecause,
            Kinds:
            [
                .. risks.Kinds.Select(kind => new DesignRiskKindAnswer(
                    kind.Kind, kind.Title, kind.Order, counted.Count(risk => risk.Kind == kind.Kind), kind.NotCheckedBecause)),
            ]);
    }

    private static IEnumerable<DesignRiskAnswer> Ranked(FamilyRisks risks)
    {
        Dictionary<string, int> rank = risks.Kinds.Select((kind, place) => (kind.Kind, place)).ToDictionary(entry => entry.Kind, entry => entry.place);
        return risks.Risks.OrderBy(risk => rank[risk.Kind]);
    }

    private static string Names(IEnumerable<string> names) => Wording.List([.. names.Select(name => $"\"{name}\"")], "or");
}
