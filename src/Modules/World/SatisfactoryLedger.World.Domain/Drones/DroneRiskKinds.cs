using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Drones;

public static class DroneRiskKinds
{
    public const string NotCheckedWithoutDrones = "The snapshot doesn't hold its drones: import the save again to check this.";

    private const string TheOwnersRule = "The drone risks settled for the ledger, checked against a real save";

    private static readonly Uri WhichDroneRisks = new("https://github.com/tmaartent/SatisfactoryLedger/issues/467");

    public static RiskKindRanking<DroneRiskKind, DroneRiskOrder> Ranking { get; } = new(Of);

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
        DroneRiskKind.NothingToCarry => new(
            "Nothing to carry",
            "Neither of the two ports has anything to send, in its inventory or on a belt into its cargo input, so the drone burns fuel for nothing. Bring cargo to one of them.",
            TheOwnersRule,
            DroneRiskOrder.DelaysOrWastes,
            WhichDroneRisks),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "A drone risk kind without its row."),
    };
}
