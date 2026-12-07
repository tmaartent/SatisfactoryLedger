namespace SatisfactoryLedger.World.Domain;

public sealed record Connection(BuildableId From, BuildableId To, int? FromPort = null, int? ToPort = null);
