namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipePieceDocument(string Id, double TopMetres, PumpLiftDocument? Lift = null, bool CarriesGas = false);
