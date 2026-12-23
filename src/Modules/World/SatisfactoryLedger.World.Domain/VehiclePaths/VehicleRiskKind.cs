namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public enum VehicleRiskKind
{
    NotEnoughStations,
    StationUnreachable,
    NoFuelOnTheRoute,
    IncompatibleStation,
    WaitCycleAtIntersections,
    StationOnThroughPath,
}
