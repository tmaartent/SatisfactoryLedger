namespace SatisfactoryLedger.World.Domain.Rails;

public static class TrainRisks
{
    extension(RailRiskReport<TrainRiskKind, TrainRisk> report)
    {
        public IEnumerable<TrainRisk> Of(Train train) => report.Risks.Where(risk => risk.Trains.Contains(train.Id));
    }

    public static RailRiskReport<TrainRiskKind, TrainRisk> Find(RailLayout layout)
    {
        List<RoutedTrain> routed =
        [
            .. layout.Trains
                .Where(train => train.Timetable.Count > 1)
                .Select(train => new RoutedTrain(train, layout.RouteOf(train))),
        ];
        List<RoutedTrain> driving = [.. routed.Where(train => TrainErrors.CanDriveItself(train.Train))];
        return TrainRiskKinds.Ranking.Checked(
            TrainErrors.Of(layout, routed)
                .Concat(WaitCycles.Of(layout, driving))
                .Concat(PathSignalRoom.Risks(layout, driving))
                .Concat(PassingLaneRoom.Risks(layout, driving))
                .Concat(StopRisks.Of(layout, driving)));
    }
}
