using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Drones;

public static class DroneRiskKinds
{
    public const string NotCheckedWithoutDrones = "The snapshot doesn't hold its drones: import the save again to check this.";

    private const string WhenToImportTheGameFile = "If the game file was imported before drone speeds were read, import it and then the save again.";

    private const string TheOwnersRule = "The drone risks settled for the ledger, checked against a real save";

    private static readonly Uri WhichDroneRisks = new("https://github.com/tmaartent/SatisfactoryLedger/issues/467");

    public static RiskKindRanking<DroneRiskKind, DroneRiskOrder> Ranking { get; } = new(Of);

    public static string? NotCheckedWithoutASpeedAt(IReadOnlyCollection<(DronePort Port, IReadOnlyList<DroneSpeedNotKnown> Drones)> ports)
    {
        ArgumentNullException.ThrowIfNull(ports);
        string[] lines =
        [
            .. ports.Select(port => $"Not checked at {NameOf(port.Port)}: {string.Join(", and ", port.Drones.Select(WhyItHasNoSpeed).Distinct())}."),
            .. ports.Any(port => port.Drones.Any(drone => drone.Fuel is not null)) ? [WhenToImportTheGameFile] : Array.Empty<string>(),
        ];
        return lines.Length > 0 ? string.Join('\n', lines) : null;
    }

    public static RiskKindRow<DroneRiskOrder> Of(DroneRiskKind kind) => kind switch
    {
        DroneRiskKind.PortWithoutPower => new(
            "Port without power",
            "No power line runs to this drone port, so it docks no drone: not its own, and none that flies there. Connect it to the power grid.",
            TheOwnersRule,
            DroneRiskOrder.StopsTheDrone,
            WhichDroneRisks),
        DroneRiskKind.DroneWithoutPairing => new(
            "Drone without a pairing",
            "A drone has its home at this port, but the port isn't paired with another one, so the drone has nowhere to fly to. Pair the port.",
            TheOwnersRule,
            DroneRiskOrder.StopsTheDrone,
            WhichDroneRisks),
        DroneRiskKind.PairingWithoutDrone => new(
            "Pairing without a drone",
            "This port is paired with another one, but it has no drone and no other port's drone flies to it, so nothing is carried. Give it a drone.",
            TheOwnersRule,
            DroneRiskOrder.StopsTheDrone,
            WhichDroneRisks),
        DroneRiskKind.NoFuelAtEitherPort => new(
            "No fuel at either port",
            "Neither of the two ports has fuel in its slot or on a belt into its fuel input, so the drone stays home once the energy it has left is used up. Bring fuel to one of them.",
            TheOwnersRule,
            DroneRiskOrder.StopsItLater,
            WhichDroneRisks),
        DroneRiskKind.CrowdedPort => new(
            "Crowded port",
            "The drones using this port, its own included, need its dock for more time than there is, so they queue there. The times of docking and flying are lowest estimates, so the dock can be busier than this. Pair some of the drones with another port.",
            TheOwnersRule,
            DroneRiskOrder.DelaysOrWastes,
            WhichDroneRisks),
        DroneRiskKind.NothingToCarry => new(
            "Nothing to carry",
            "Neither of the two ports has anything to send, in its inventory, or on a belt or in a container on the line into its cargo input, so the drone burns fuel for nothing. Bring cargo to one of them.",
            TheOwnersRule,
            DroneRiskOrder.DelaysOrWastes,
            WhichDroneRisks),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A drone risk kind without its row."),
    };

    private static string WhyItHasNoSpeed(DroneSpeedNotKnown drone) => drone.Fuel is null
        ? $"no fuel is known for the drone from {NameOf(drone.Home)}"
        : $"no speed is known for the fuel of the drone from {NameOf(drone.Home)}";

    private static string NameOf(DronePort port) => port.Name.Length > 0 ? port.Name : "a port without a name";
}
