namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Train(BuildableId Id, string Name, IReadOnlyList<Car> Cars, IReadOnlyList<BuildableId> Timetable)
{
    public const double CarLengthMetres = 16;

    private const double MeasuredWithin = 1;

    public double LengthMetres => Cars.Count * CarLengthMetres;

    public bool FitsIn(double metres) => LengthMetres <= metres + MeasuredWithin;

    public bool WagonsFitIn(double metres) => ThroughLastWagonMetres <= metres + MeasuredWithin;

    private double ThroughLastWagonMetres =>
        IsTwoHeaded ? Math.Max(ThroughLastWagon([.. Cars]), ThroughLastWagon([.. Cars.Reverse()])) : ThroughLastWagon([.. FrontFirst]);

    private static double ThroughLastWagon(List<Car> driven) =>
        (driven.FindLastIndex(car => car.Kind != CarKind.Locomotive) + 1) * CarLengthMetres;

    public bool IsTwoHeaded =>
        Cars.Any(car => car.Kind == CarKind.Locomotive && !car.FacesBackwards)
        && Cars.Any(car => car.Kind == CarKind.Locomotive && car.FacesBackwards);

    public IReadOnlyList<Car> FrontFirst =>
        Cars is [{ Kind: CarKind.Locomotive, FacesBackwards: false }, ..] ? Cars : [.. Cars.Reverse()];
}
