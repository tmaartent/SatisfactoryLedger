using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.Rails;

internal sealed record UnpredictableLegResponse(StopResponse? From, StopResponse? To, LegProblem Why, string WhyText);
