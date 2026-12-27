using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record LegResponse(
    StopResponse From,
    StopResponse To,
    IReadOnlyList<string> Tracks,
    IReadOnlyList<int> Blocks,
    double LengthMetres,
    LegProblem? Problem,
    string? ProblemText);
