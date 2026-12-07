using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record PipeEnd(
    BuildableId Building,
    BuildableId Pipe,
    bool IsStation,
    bool PutsIn,
    Rate? Rate = null,
    double? EndMetres = null,
    ItemId? Fluid = null,
    bool IsSecondaryOutput = false);
