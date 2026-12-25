namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneRouteDocument(string Paired, decimal DistanceMetres, decimal? LatestTripSeconds);
