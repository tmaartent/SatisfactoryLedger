namespace SatisfactoryLedger.World.Domain.Rails;

public sealed record Train(BuildableId Id, string Name, IReadOnlyList<Vehicle> Vehicles, IReadOnlyList<BuildableId> Timetable)
{
    public const double VehicleLengthMetres = 16;

    public double LengthMetres => Vehicles.Count * VehicleLengthMetres;

    public bool IsTwoHeaded =>
        Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && !vehicle.FacesBackwards)
        && Vehicles.Any(vehicle => vehicle.Kind == VehicleKind.Locomotive && vehicle.FacesBackwards);

    public IReadOnlyList<Vehicle> FrontFirst =>
        Vehicles is [{ Kind: VehicleKind.Locomotive, FacesBackwards: false }, ..] ? Vehicles : [.. Vehicles.Reverse()];
}
