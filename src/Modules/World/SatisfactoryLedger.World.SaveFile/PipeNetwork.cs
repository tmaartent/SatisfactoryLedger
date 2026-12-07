using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal sealed record PipeNetwork(BuildableId Hub, IReadOnlyList<BuildableId> Pipes)
{
    public static BuildableId HubOf(BuildableId firstPipe) => BuildableId.Of($"PipeNetwork:{firstPipe.Id}");
}