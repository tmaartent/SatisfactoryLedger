using SatisfactoryLedger.World.Domain.Pipes;

namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record TrainStanding(
    TrainStation From,
    TrainStation To,
    Signal Signal,
    PointInMetres Place,
    IReadOnlyList<Track> Room,
    double RoomMetres,
    IReadOnlyList<TrackSpan> Stands,
    IReadOnlyList<TrackSpan> Tail,
    IReadOnlyList<Vehicle> Vehicles)
{
    internal TrainRisk RiskOf(TrainRiskKind kind, Train train) => new(
        kind,
        [train.Id],
        From,
        To,
        TrainRiskSite.Signal,
        Signal.Id,
        [.. Room.Select(track => track.Id)],
        [new DesignRiskNumber("train length", Metres: train.LengthMetres), new DesignRiskNumber("room", Metres: RoomMetres)],
        Place);
}
