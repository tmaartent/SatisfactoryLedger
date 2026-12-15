namespace SatisfactoryLedger.World.Contracts.Pipes;

[Flags]
public enum KnownPipeFacts
{
    None = 0,
    PumpDirection = 1,
    PumpPowerAndValveDirection = 2,
    Gases = 4,
}
