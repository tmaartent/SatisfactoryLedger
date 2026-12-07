namespace SatisfactoryLedger.World.Snapshots;

internal sealed record DroneDocument(string Paired, decimal DistanceMetres, decimal? LatestTripSeconds);