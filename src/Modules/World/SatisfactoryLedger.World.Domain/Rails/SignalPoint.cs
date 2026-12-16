namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record SignalPoint(TrackEnd First, TrackEnd Second, IReadOnlyList<(Signal Signal, TrackEnd From, TrackEnd Into)> Signals, bool BothWays);
