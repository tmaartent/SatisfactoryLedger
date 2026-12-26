using SatisfactoryLedger.Mcp.Answers;
using SatisfactoryLedger.Mcp.LedgerApi;

namespace SatisfactoryLedger.Mcp.DesignRisks;

internal sealed class DroneRisks(LedgerClient ledger) : IDesignRiskFamily
{
    public string Name => "drone";

    public async Task<WorkedOut<FamilyRisks>> ReadAsync(string snapshotId, CancellationToken cancellationToken) =>
        (await ledger.GetDronesAsync(snapshotId, cancellationToken)).Map(Of);

    private FamilyRisks Of(DronesResponse drones)
    {
        Dictionary<string, RiskKindResponse> kindOf = drones.RiskKinds.ToDictionary(kind => kind.Kind);
        ILookup<int, DroneResponse> dronesOf = drones.Drones
            .SelectMany(drone => drone.RiskIndexes.Select(index => (Index: index, Drone: drone)))
            .ToLookup(entry => entry.Index, entry => entry.Drone);
        return new FamilyRisks(
            drones.RiskKinds,
            drones.RisksNotCheckedBecause,
            [.. drones.Risks.Select((risk, index) => AnswerOf(risk, kindOf[risk.Kind], [.. dronesOf[index]]))]);
    }

    private DesignRiskAnswer AnswerOf(DroneRiskResponse risk, RiskKindResponse kind, IReadOnlyList<DroneResponse> drones)
    {
        string[] flights =
        [
            .. drones
                .Select(drone => drone.PairedWith is { } paired ? $"from {NameOf(drone.Home)} to {NameOf(paired)}" : null)
                .OfType<string>(),
        ];
        string where = (risk.Port.Name.Length > 0 ? risk.Port.Name : "A port without a name")
            + flights.Length switch
            {
                0 => "",
                1 => $", with the drone {flights[0]}",
                _ => $", with the drones {Wording.List(flights)}",
            };
        IEnumerable<DronePortResponse> ports = [risk.Port, .. drones.SelectMany(drone => new[] { drone.Home, drone.PairedWith }).OfType<DronePortResponse>()];
        return DesignRiskAnswer.Of(
            Name, kind, where, ports.Select(port => port.Name).Where(name => name.Length > 0), risk.Port.Position, risk.Numbers);
    }

    private static string NameOf(DronePortResponse port) => port.Name.Length > 0 ? port.Name : "a port without a name";
}
