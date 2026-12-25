using SatisfactoryLedger.World.Domain.Risks;

namespace SatisfactoryLedger.World.Domain.Drones;

public sealed record DroneRisk(DroneRiskKind Kind, BuildableId Port, IReadOnlyList<BuildableId> Drones, bool UnderThePort) : IRisk<DroneRiskKind>;
