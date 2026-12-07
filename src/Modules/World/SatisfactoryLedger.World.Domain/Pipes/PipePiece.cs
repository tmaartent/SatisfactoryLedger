namespace SatisfactoryLedger.World.Domain.Pipes;

public sealed record PipePiece(BuildableId Id, double TopMetres, PumpLift? Lift = null, bool CarriesGas = false)
{
    public double Headroom(double reachMetres) => reachMetres - TopMetres;
}
