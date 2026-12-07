namespace SatisfactoryLedger.World.Snapshots;

internal sealed record ConnectionDocument(string From, string To, int? FromPort = null, int? ToPort = null);