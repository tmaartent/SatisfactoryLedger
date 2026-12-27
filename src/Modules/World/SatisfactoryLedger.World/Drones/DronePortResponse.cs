using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DronePortResponse(
    string Id,
    string Name,
    DesignRiskPosition Position,
    DronePortReferenceResponse? PairedWith,
    double? FlatDistanceMetres,
    bool CanRefuel,
    IReadOnlyList<int> BasedIndexes,
    IReadOnlyList<int> FlyingInIndexes,
    IReadOnlyList<int> QueueingIndexes,
    IReadOnlyList<int> RiskIndexes)
{
    public static DronePortResponse From(DronePortResult port) => new(
        port.Id,
        port.Name,
        new DesignRiskPosition(port.Position.X, port.Position.Y, port.Position.Z),
        port.PairedWith is { } paired ? DronePortReferenceResponse.From(paired) : null,
        (double?)port.FlatDistanceMetres,
        port.CanRefuel,
        port.BasedIndexes,
        port.FlyingInIndexes,
        port.QueueingIndexes,
        port.RiskIndexes);
}
