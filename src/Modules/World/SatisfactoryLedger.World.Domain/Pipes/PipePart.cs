using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A piece of a pipe network, as the design risks see it (#133).</summary>
/// <param name="HasPower">For a pump, whether a power line is wired to it; null for every other piece, and when the
/// snapshot doesn't say.</param>
/// <param name="Outlet">For a pump or valve, the piece it pushes or lets fluid into; null when the snapshot doesn't say.</param>
/// <param name="FlowLimit">For a valve, the limit the player set; null when it limits nothing.</param>
/// <param name="CarriesGas">Its network carries a gas (BR-A22): no buffer belongs on it, and no height matters.</param>
/// <param name="IsSegment">A pipe with a curve, as against a pump, valve, junction or buffer.</param>
/// <param name="BufferTopMetres">For a fluid buffer, how high its top is: its base plus 8 m, or 12 m for an industrial one.</param>
/// <param name="IsMk2">A Mk.2 pipe, which carries 600 m³/min at most.</param>
/// <param name="BottomMetres">For a pipe, its lowest point.</param>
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
    double? BottomMetres = null);
