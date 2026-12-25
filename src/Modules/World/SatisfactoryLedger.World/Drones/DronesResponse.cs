using SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DronesResponse(bool HoldsDrones, IReadOnlyList<DroneResponse> Drones, IReadOnlyList<DronePortResponse> Ports)
{
    public static DronesResponse From(DronesResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new DronesResponse(result.HoldsDrones, [.. result.Drones.Select(DroneResponse.From)], [.. result.Ports.Select(DronePortResponse.From)]);
    }
}
