namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>One design risk (#133): its kind, and the piece it's about.</summary>
/// <param name="Machines">The buildings at the ends of its network's pipes.</param>
/// <param name="Unconnected">Its network has no machine or extractor on it, only stations, buffers and pipes, like an
/// unused blueprint's: still a design risk (decided 2026-12-02), shown apart (2026-12-07).</param>
/// <param name="Numbers">What triggered it, when a number did.</param>
/// <param name="Placement">For a secondary output not at the bottom, whether it comes last or shares evenly.</param>
public sealed record DesignRisk(
    DesignRiskKind Kind,
    BuildableId Piece,
    IReadOnlyList<BuildableId> Machines,
    bool Unconnected,
    IReadOnlyList<DesignRiskNumber> Numbers,
    SecondaryOutputPlacement? Placement = null);
