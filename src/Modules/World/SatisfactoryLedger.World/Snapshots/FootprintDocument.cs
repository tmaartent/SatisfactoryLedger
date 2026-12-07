namespace SatisfactoryLedger.World.Snapshots;

internal sealed record FootprintDocument(string Id, decimal MinX, decimal MinY, decimal MaxX, decimal MaxY, IReadOnlyList<VolumeDocument>? Volumes = null);