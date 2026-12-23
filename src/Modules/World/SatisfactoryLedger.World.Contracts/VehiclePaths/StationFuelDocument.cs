namespace SatisfactoryLedger.World.Contracts.VehiclePaths;

public sealed record StationFuelDocument(IReadOnlyList<string> InSlot, string? Belt);
