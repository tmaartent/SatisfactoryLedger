using SatisfactoryLedger.World.Contracts.Drones;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DroneRiskResponse(DroneRiskKind Kind, DronePortResponse Port);
