namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehicleLegResponse(VehicleStopResponse From, VehicleStopResponse To, double? LengthMetres, string? ProblemText);
