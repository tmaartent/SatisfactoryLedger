using SatisfactoryLedger.World.Contracts.Rails;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DronePortDocument(
    string Id,
    string ClassName,
    string Name,
    PositionDocument Place,
    double Yaw,
    bool HasPowerLine,
    IReadOnlyList<string> FuelInSlot,
    string? FuelBelt,
    string? CargoBelt,
    IReadOnlyDictionary<string, decimal> ToSend,
    DroneRouteDocument? Route,
    bool? CanRefuel = null,
    bool? HasCargoToSend = null);
