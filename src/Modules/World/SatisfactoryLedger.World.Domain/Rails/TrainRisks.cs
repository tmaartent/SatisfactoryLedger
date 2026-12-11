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
        return new TrainRiskReport(
            [
                .. TrainErrors.Of(layout, routed)
                    .Concat(WaitCycles.Of(layout, routed))
                    .Concat(PathSignalRoom.Risks(layout, routed))
                    .Concat(PassingSidingRoom.Risks(layout, routed))
                    .Concat(StopRisks.Of(layout, routed))
                    .OrderBy(risk => rank[risk.Kind]),
            ],
            new Dictionary<TrainRiskKind, string>());
    }
}
