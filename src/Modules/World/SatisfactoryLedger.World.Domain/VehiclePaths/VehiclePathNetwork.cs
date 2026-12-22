namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record VehiclePathNetwork(IReadOnlyList<VehiclePath> Paths, IReadOnlySet<BuildableId> Nodes, IReadOnlyList<TruckStation> Stations);
