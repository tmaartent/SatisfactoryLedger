using System.Text.Json.Serialization;

using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Snapshots;

internal sealed record TransportTierDocument(string Id, int CapacityPerMinute)
{
    [JsonIgnore]
    public BuildableKind BuildableKind => GameClasses.KindOf(Id);
}