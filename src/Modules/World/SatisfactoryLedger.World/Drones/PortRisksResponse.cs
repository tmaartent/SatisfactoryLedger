using SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Drones;

internal sealed record PortRisksResponse(DronePortResponse Port, DronePortResponse? PairedWith, double? FlatDistanceMetres, bool CanRefuel, IReadOnlyList<int> RiskIndexes)
{
    public static PortRisksResponse From(PortRisksResult port) => new(
        DronePortResponse.From(port.Port),
        port.PairedWith is { } paired ? DronePortResponse.From(paired) : null,
        (double?)port.FlatDistanceMetres,
        port.CanRefuel,
        port.RiskIndexes);
}
