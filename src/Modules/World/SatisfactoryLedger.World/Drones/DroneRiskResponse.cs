using SatisfactoryLedger.World.Contracts.Drones;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Drones;

internal sealed record DroneRiskResponse(DroneRiskKind Kind, DronePortResponse Port, IReadOnlyList<DesignRiskNumber> Numbers);
