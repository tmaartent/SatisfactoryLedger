namespace SatisfactoryLedger.World.Contracts.Drones;

public enum DroneRiskKind
{
    PortWithoutPower,
    DroneWithoutPairing,
    PairingWithoutDrone,
    NoFuelAtEitherPort,
    CrowdedPort,
    NothingToCarry,
}
