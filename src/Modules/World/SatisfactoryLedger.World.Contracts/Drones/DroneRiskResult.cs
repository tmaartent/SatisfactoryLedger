using SatisfactoryLedger.World.Contracts.Risks;

namespace SatisfactoryLedger.World.Contracts.Drones;

public sealed record DroneRiskResult(DroneRiskKind Kind, DronePortReferenceResult Port, IReadOnlyList<DesignRiskNumberDocument> Numbers);
