namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A piece of a pipe network, as the design risks see it (#133).</summary>
/// <param name="HasPower">For a pump, whether a power line is wired to it; null for every other piece, and when the
/// snapshot doesn't say.</param>
/// <param name="Outlet">For a pump or valve, the piece it pushes or lets fluid into; null when the snapshot doesn't say.</param>
public sealed record PipePart(BuildableId Id, PipePartKind Kind, bool? HasPower = null, BuildableId? Outlet = null);
