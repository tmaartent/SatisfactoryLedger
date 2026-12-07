namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>What a piece of a pipe network is, as the design risks tell them apart (#133).</summary>
public enum PipePartKind
{
    Pipe,
    Junction,
    Pump,
    Valve,
    Buffer,
}
