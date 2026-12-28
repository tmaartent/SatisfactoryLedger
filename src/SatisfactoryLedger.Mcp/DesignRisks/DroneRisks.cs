using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class DroneRisks(LedgerClient ledger) : IDesignRiskFamily
{
    private const string Family = "drone";

    public string Name => Family;

    public static FamilyRisks Of(DronesResponse drones, IEnumerable<int> of)
    {
        ILookup<int, DroneResponse> dronesOf = drones.Drones
            .SelectMany(drone => drone.RiskIndexes.Select(index => (Index: index, Drone: drone)))
            .ToLookup(entry => entry.Index, entry => entry.Drone);
        return FamilyRisks.Of(
            drones.RiskKinds,
            drones.RisksNotCheckedBecause,
            of.Distinct().Order(),
            index => drones.Risks[index].Kind,
            (index, kind) => AnswerOf(drones.Risks[index], kind, [.. dronesOf[index]]));
    }

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await ledger.GetDronesAsync(snapshotId, cancellationToken)).Map(drones => Of(drones, Enumerable.Range(0, drones.Risks.Count)));

    private static DesignRiskAnswer AnswerOf(DroneRiskResponse risk, RiskKindResponse kind, IReadOnlyList<DroneResponse> drones)
    {
        string[] flights =
        [
            .. drones
                .Select(drone => drone.PairedWith is { } paired ? $"from {Wording.DronePort(drone.Home.Name)} to {Wording.DronePort(paired.Name)}" : null)
                .OfType<string>(),
        ];
        string where = Wording.Sentence(Wording.DronePort(risk.Port.Name))
            + flights.Length switch
            {
                0 => "",
                1 => $", with the drone {flights[0]}",
                _ => $", with the drones {Wording.List(flights)}",
            };
        IEnumerable<DronePortReferenceResponse> ports = [risk.Port, .. drones.SelectMany(drone => new[] { drone.Home, drone.PairedWith }).OfType<DronePortReferenceResponse>()];
        return DesignRiskAnswer.Of(Family, kind, where, ports.Select(port => Wording.DronePort(port.Name)), risk.Port.Position, risk.Numbers);
    }
}
