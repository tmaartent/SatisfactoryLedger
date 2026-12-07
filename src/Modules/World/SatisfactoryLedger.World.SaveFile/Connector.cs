using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal sealed record Connector(BuildableId Owner, string Path, Port Port, string? LinkedTo, int? Index = null);