namespace SatisfactoryLedger.World.Contracts.Pipes;

public sealed record PipeEndDocument(
    string Building,
    string Pipe,
    bool IsStation,
    bool PutsIn,
    string? Rate = null,
    double? EndMetres = null,
    string? Fluid = null,
    bool IsSecondaryOutput = false);
