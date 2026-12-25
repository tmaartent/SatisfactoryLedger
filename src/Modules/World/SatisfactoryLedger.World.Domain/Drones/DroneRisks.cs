using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Drones;

public static class DroneRisks
{
    public static RiskReport<DroneRiskKind, DroneRisk> Find(DroneLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return DroneRiskKinds.Ranking.Checked(layout.Ports.SelectMany(port => RisksOf(layout, port)));
    }

    private static IEnumerable<DroneRisk> RisksOf(DroneLayout layout, DronePort port)
    {
        ILookup<bool, BuildableId> usingItByFlying = layout.DronesUsing(port.Id).ToLookup(drone => layout.FlightOf(drone) is not null, drone => drone.Id);
        bool oneStaysHome = usingItByFlying[false].Any();
        if (!port.HasPowerLine && usingItByFlying.Count > 0)
        {
            yield return new DroneRisk(DroneRiskKind.PortWithoutPower, port.Id, [.. usingItByFlying[true]], UnderThePort: oneStaysHome);
        }

        if (oneStaysHome)
        {
            yield return new DroneRisk(DroneRiskKind.DroneWithoutPairing, port.Id, [], UnderThePort: true);
        }

        if (port.Route is not null && usingItByFlying.Count == 0)
        {
            yield return new DroneRisk(DroneRiskKind.PairingWithoutDrone, port.Id, [], UnderThePort: true);
        }
    }
}
