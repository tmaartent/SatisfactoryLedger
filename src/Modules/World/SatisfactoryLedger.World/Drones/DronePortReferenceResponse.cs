using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DronePortReferenceResponse(string Id, string Name, DesignRiskPosition Position)
{
    public static DronePortReferenceResponse From(DronePortReferenceResult port) => new(port.Id, port.Name, new DesignRiskPosition(port.Position.X, port.Position.Y, port.Position.Z));
}
