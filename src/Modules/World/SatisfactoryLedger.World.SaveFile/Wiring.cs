using SatisfactoryLedger.World.Domain;

namespace SatisfactoryLedger.World.SaveFile;

internal sealed record Wiring(
    IReadOnlyList<Connection> Connections, IReadOnlyList<PipeNetwork> PipeNetworks, IReadOnlyList<(BuildableId A, BuildableId B)> PipeLinks);