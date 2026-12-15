namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Train(BuildableId Id, string Name, IReadOnlyList<Vehicle> Vehicles, IReadOnlyList<BuildableId> Timetable)
{
    public const double VehicleLengthMetres = 16;

    private const double MeasuredWithin = 1;

    public double LengthMetres => Vehicles.Count * VehicleLengthMetres;

    public bool FitsIn(double metres) => LengthMetres <= metres + MeasuredWithin;

    public bool WagonsFitIn(double metres) => ThroughLastWagonMetres <= metres + MeasuredWithin;

    private double ThroughLastWagonMetres =>
        IsTwoHeaded ? Math.Max(ThroughLastWagon([.. Vehicles]), ThroughLastWagon([.. Vehicles.Reverse()])) : ThroughLastWagon([.. FrontFirst]);

    private static double ThroughLastWagon(List<Vehicle> driven) =>
        (driven.FindLastIndex(vehicle => vehicle.Kind != VehicleKind.Locomotive) + 1) * VehicleLengthMetres;

    public bool IsTwoHeaded =>
        Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && !vehicle.FacesBackwards)
        && Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && vehicle.FacesBackwards);

    public IReadOnlyList<Vehicle> FrontFirst =>
        Vehicles is [{ Kind: VehicleKind.Locomotive, FacesBackwards: false }, ..] ? Vehicles : [.. Vehicles.Reverse()];
}
