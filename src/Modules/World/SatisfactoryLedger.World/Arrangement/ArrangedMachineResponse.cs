using SatisfactoryLedger.World.Snapshots;

namespace SatisfactoryLedger.World.Arrangement;

internal sealed record ArrangedMachineResponse(Guid FactoryId, string Id, string ClassName, PositionDocument Position, double Yaw);
