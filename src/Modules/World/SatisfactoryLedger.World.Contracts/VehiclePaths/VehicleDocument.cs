namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record VehicleDocument(
    string Id,
    VehicleType Type,
    string Name,
    IReadOnlyList<string> Stops,
    string? Error = null,
    string? Fuel = null,
    SavedPlaceDocument? SavedPlace = null);
