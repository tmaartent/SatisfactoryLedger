namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A pattern in a pipe network the Pipeline Manual says will fail (#133).</summary>
public enum DesignRiskKind
{
    /// <summary>A pump with no power line (pp. 5, 7).</summary>
    PumpWithoutPower,

    /// <summary>A pump that pushes towards where the fluid comes from (p. 7).</summary>
    PumpBuiltBackwards,

    /// <summary>A valve that points towards where the fluid comes from (p. 10).</summary>
    ValveBuiltBackwards,
}
