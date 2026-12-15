namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipePartDocument(
    string Id,
    PipePartKind Kind,
    PipePositionDocument? Position = null,
    bool? HasPower = null,
    string? Outlet = null,
    string? FlowLimit = null,
    bool IsSegment = false,
    double? BufferTopMetres = null,
    bool IsMk2 = false,
    double? BottomMetres = null,
    double? TopMetres = null);
