namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainStanding(
    TrainStation From,
    TrainStation To,
    Signal Signal,
    PointInMetres Place,
    IReadOnlyList<Track> Room,
    double RoomMetres,
    IReadOnlyList<RouteStretch> Stands,
    IReadOnlyList<RouteStretch> Tail);
