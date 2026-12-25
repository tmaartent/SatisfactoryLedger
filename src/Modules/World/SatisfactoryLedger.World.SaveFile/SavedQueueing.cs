using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedQueueing(BuildableId Port, decimal Seconds);
