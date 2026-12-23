namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public enum VehicleRiskKind
{
    NotEnoughStations,
    StationUnreachable,
    NoFuelOnTheRoute,
    IncompatibleStation,
    FuelStopCantKeepUp,
    WaitCycleAtIntersections,
    StationOnThroughPath,
}
