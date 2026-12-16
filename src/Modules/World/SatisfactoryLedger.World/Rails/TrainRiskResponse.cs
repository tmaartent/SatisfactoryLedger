using SatisfactoryLedger.World.Contracts.Rails;
using SatisfactoryLedger.World.DesignRisks;

namespace SatisfactoryLedger.World.Rails;

internal sealed record TrainRiskResponse(
    TrainRiskKind Kind,
    IReadOnlyList<string> Trains,
    StopResponse? From,
    StopResponse? To,
    TrainRiskSite Site,
    string SitsAt,
    IReadOnlyList<string> Tracks,
    DesignRiskPosition? Position,
    IReadOnlyList<DesignRiskNumber> Numbers,
    IReadOnlyList<string> HeldUp,
    TrainStandingResponse? Standing);
