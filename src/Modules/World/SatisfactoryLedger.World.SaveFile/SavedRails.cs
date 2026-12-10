using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.SaveFile;

public sealed record SavedRails(IReadOnlyList<SavedTrack> Tracks, IReadOnlyList<TrackJoin> Joins)
{
    public static SavedRails None { get; } = new([], []);

    public IReadOnlyList<Signal> Signals { get; init; } = [];

    public IReadOnlyList<TrainStation> Stations { get; init; } = [];

    public IReadOnlyList<BufferStop> BufferStops { get; init; } = [];

    public IReadOnlyList<Train> Trains { get; init; } = [];
}
