using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedDroneRoute(BuildableId Paired, decimal DistanceMetres, decimal? LatestTripSeconds);