using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record PipePart(
    BuildableId Id,
    PipePartKind Kind,
    bool? HasPower = null,
    BuildableId? Outlet = null,
    Rate? FlowLimit = null,
    bool CarriesGas = false,
    bool IsSegment = false,
    double? BufferTopMetres = null,
    bool IsMk2 = false,
    double? BottomMetres = null,
    double? TopMetres = null);
