using SatisfactoryLedger.World.Contracts.VehiclePaths;

namespace SatisfactoryLedger.World.Map;

internal sealed record PathVerdictResponse(VehicleType Vehicle, string Verdict, double VirtualLengthMetres);
