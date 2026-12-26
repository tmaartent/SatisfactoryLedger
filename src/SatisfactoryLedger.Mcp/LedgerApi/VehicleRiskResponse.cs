namespace SatisfactoryLedger.Mcp.LedgerApi;

internal sealed record VehicleRiskResponse(
    string Kind,
    IReadOnlyList<string> Vehicles,
    string SitsAt,
    VehicleStopResponse? From,
    VehicleStopResponse? Stop,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    IReadOnlyList<VehicleWaitResponse> Waits,
    IReadOnlyList<string> Docking,
    IReadOnlyList<string> HeldUp,
    FuelStopResponse? FuelStop);
