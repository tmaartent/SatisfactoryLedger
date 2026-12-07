namespace SatisfactoryLedger.World.Analysis;

internal sealed record FactoryOutput(
    string Item,
    double Now,
    double AtFullSpeed,
    double ReceiversNeed,
    double OthersBring,
    double Short,
    double Sunk,
    double CannotLeave,
    IReadOnlyList<OutputDestination> Destinations);