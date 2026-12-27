using ModelContextProtocol;

using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.Catalog;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class DesignRiskFamilies(IEnumerable<IDesignRiskFamily> families)
{
    private const string Ready = "ready";
    private const string Pending = "pending";
    private const string Failed = "failed";

    private readonly IReadOnlyList<IDesignRiskFamily> _families = [.. families];

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(TrainResponse train, RailsResponse rails) => TrainRisks.Of(rails, train.RiskIndexes).WorstFirst;

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(VehicleResponse vehicle, VehiclesResponse vehicles, GameData game) =>
        VehicleRisks.Of(vehicles, vehicle.RiskIndexes, game).WorstFirst;

    public static IReadOnlyList<DesignRiskAnswer> RisksOf(DronePortResponse port, DronesResponse drones) =>
        DroneRisks.Of(drones, [.. port.RiskIndexes, .. port.BasedIndexes.Concat(port.FlyingInIndexes).SelectMany(index => drones.Drones[index].RiskIndexes)]).WorstFirst;

    public async Task<DesignRisksSummary> SummaryAsync(string snapshotId, CancellationToken cancellationToken)
    {
        List<DesignRiskFamilySummary> summaries = [];
        foreach (IDesignRiskFamily family in _families)
        {
            summaries.Add(await family.ReadAsync(snapshotId, cancellationToken) switch
            {
                WorkedOut<FamilyRisks>.Ready ready => SummaryOf(family.Name, ready.Answer),
                WorkedOut<FamilyRisks>.Failed failed => new DesignRiskFamilySummary(family.Name, Failed, Reason: failed.Reason),
                _ => new DesignRiskFamilySummary(family.Name, Pending, Reason: "Still being worked out: ask again in a little while."),
            });
        }

        return new DesignRisksSummary(snapshotId, summaries.Sum(summary => summary.Total ?? 0), summaries);
    }

    public async Task<DesignRisksInBrief> InBriefAsync(string snapshotId, CancellationToken cancellationToken)
    {
        DesignRisksSummary summary = await SummaryAsync(snapshotId, cancellationToken);
        return new DesignRisksInBrief(
            summary.Total,
            "Design risks are not findings: they say what will fail by design. Call get_design_risks_summary for them by family and kind."
            + Left(Pending, "Not counted yet")
            + Left(Failed, "Failed, so not counted"));

        string Left(string status, string words)
        {
            string[] families = [.. summary.Families.Where(family => family.Status == status).Select(family => family.Family)];
            return families.Length == 0 ? "" : $" {words}: the {Wording.List(families)} risks.";
        }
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

        List<DesignRiskAnswer> chosen = [.. risks.WorstFirst.Where(risk => (kind is null || risk.Kind == kind) && (includeUnused || risk.Unused != true))];
        return new DesignRisksPage(family, kind, chosen.Count, risks.NotChecked(kind), [.. chosen.Take(Math.Max(1, limit))]);
    }

    private static DesignRiskFamilySummary SummaryOf(string family, FamilyRisks risks)
    {
        List<DesignRiskAnswer> counted = [.. risks.WorstFirst.Where(risk => risk.Unused != true)];
        int unused = risks.WorstFirst.Count - counted.Count;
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

    private static string Names(IEnumerable<string> names) => Wording.List([.. names.Select(name => $"\"{name}\"")], "or");
}
