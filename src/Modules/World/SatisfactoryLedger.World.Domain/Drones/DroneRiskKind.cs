namespace SatisfactoryLedger.World.Domain.Drones;

public enum DroneRiskKind
{
    PortWithoutPower,
    DroneWithoutPairing,
    PairingWithoutDrone,
    NoFuelAtEitherPort,
    CrowdedPort,
    NothingToCarry,
}
