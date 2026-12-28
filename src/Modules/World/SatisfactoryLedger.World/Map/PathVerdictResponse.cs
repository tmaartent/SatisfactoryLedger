using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Map;

internal sealed record PathVerdictResponse(VehicleType Vehicle, string VehicleTypeName, string Verdict, double VirtualLengthMetres);
