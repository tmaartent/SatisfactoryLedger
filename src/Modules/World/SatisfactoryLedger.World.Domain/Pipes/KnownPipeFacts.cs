namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>What a snapshot says about its pipe pieces, by the version it was read in (#133): a check without its facts is left out.</summary>
[Flags]
public enum KnownPipeFacts
{
    None = 0,

    /// <summary>Which way a pump pushes: since snapshot version 15.</summary>
    PumpDirection = 1,

    /// <summary>Whether a pump has a power line, and which way a valve points: since version 16.</summary>
    PumpPowerAndValveDirection = 2,

    /// <summary>Which networks carry a gas: since version 16, as #133 takes every pipe fact the checks read.</summary>
    Gases = 4,
}
