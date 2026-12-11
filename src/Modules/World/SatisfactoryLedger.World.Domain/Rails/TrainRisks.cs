namespace SatisfactoryLedger.World.Domain.Rails;

public static class TrainRisks
{
    public static TrainRiskReport Find(RailLayout layout)
    {
        Dictionary<TrainRiskKind, int> rank = TrainRiskKinds.InOrder
            .Select((kind, place) => (Kind: kind, Place: place))
            .ToDictionary(entry => entry.Kind, entry => entry.Place);
        List<RoutedTrain> routed =
        [
            .. layout.Trains
                .Where(train => train.Timetable.Count > 1)
                .Select(train => new RoutedTrain(train, layout.RouteOf(train))),
        ];
        List<RoutedTrain> driving = [.. routed.Where(train => TrainErrors.CanDriveItself(train.Train))];
        return new TrainRiskReport(
            [
                .. TrainErrors.Of(layout, routed)
                    .Concat(WaitCycles.Of(layout, driving))
                    .Concat(PathSignalRoom.Risks(layout, driving))
                    .Concat(PassingSidingRoom.Risks(layout, driving))
                    .Concat(StopRisks.Of(layout, driving))
                    .OrderBy(risk => rank[risk.Kind]),
            ],
            new Dictionary<TrainRiskKind, string>());
    }
}
