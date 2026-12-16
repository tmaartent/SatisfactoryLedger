namespace SatisfactoryLedger.World.Contracts.Rails;

public sealed record TrainDocument(string Id, string Name, IReadOnlyList<VehicleDocument> Vehicles, IReadOnlyList<string> Timetable);
