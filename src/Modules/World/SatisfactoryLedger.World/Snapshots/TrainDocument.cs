namespace SatisfactoryLedger.World.Snapshots;

internal sealed record TrainDocument(string Id, string Name, IReadOnlyList<VehicleDocument> Vehicles, IReadOnlyList<string> Timetable);
