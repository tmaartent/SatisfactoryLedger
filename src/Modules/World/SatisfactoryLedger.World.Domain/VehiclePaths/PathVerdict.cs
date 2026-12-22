namespace SatisfactoryLedger.World.Domain.VehiclePaths;

public sealed record PathVerdict(VehicleType For, string Verdict, double VirtualLengthMetres)
{
    public bool IsValid => Verdict == "Valid";
}
