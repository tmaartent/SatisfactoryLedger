using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneRiskResult(DroneRiskKind Kind, DronePortResult Port, IReadOnlyList<DesignRiskNumberDocument> Numbers);
