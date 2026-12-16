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
    IReadOnlyList<Vehicle> Vehicles,
    Block? Ahead)
{
    internal static IEnumerable<TrainRisk> RisksOf(TrainRiskKind kind, IEnumerable<(Train Train, TrainStanding Standing)> tooLong) =>
        tooLong
            .GroupBy(held => (held.Standing.Signal.Id, held.Standing.RoomMetres))
            .Select(atOneSignal =>
            {
                List<Train> trains = [.. atOneSignal.Select(held => held.Train).Distinct().OrderByDescending(train => train.LengthMetres)];
                TrainStanding standing = atOneSignal.First(held => held.Train == trains[0]).Standing;
                bool oneLeg = atOneSignal.All(held => held.Standing.From == standing.From && held.Standing.To == standing.To);
                return new TrainRisk(
                    kind,
                    [.. trains.Select(train => train.Id)],
                    oneLeg ? standing.From : null,
                    oneLeg ? standing.To : null,
                    TrainRiskSite.Signal,
                    standing.Signal.Id,
                    [.. standing.Room.Select(track => track.Id)],
                    [new DesignRiskNumber("train length", Metres: trains[0].LengthMetres), new DesignRiskNumber("room", Metres: standing.RoomMetres)],
                    standing.Place) { Standing = standing };
            });
}
