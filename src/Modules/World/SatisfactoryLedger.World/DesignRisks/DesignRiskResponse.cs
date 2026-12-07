using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>One design risk of a snapshot (#133): its kind, and the piece it's about.</summary>
/// <param name="Position">Where the piece stands; a pipe by its middle. Null when the snapshot doesn't say.</param>
/// <param name="Machines">The buildings at the ends of its network's pipes.</param>
/// <param name="Numbers">What triggered it, each a named value with its unit: the height left near the limit, rates.</param>
/// <param name="Placement">For a secondary output not at the bottom, whether it comes last or shares evenly.</param>
/// <param name="Unconnected">Its network has no machine or extractor on it, only stations, buffers and pipes.</param>
internal sealed record DesignRiskResponse(DesignRiskKind Kind, string Piece, DesignRiskPosition? Position, IReadOnlyList<DesignRiskMachine> Machines, bool Unconnected, IReadOnlyList<DesignRiskNumber> Numbers, SecondaryOutputPlacement? Placement);

