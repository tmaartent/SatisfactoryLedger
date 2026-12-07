namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>A pattern in a pipe network the Pipeline Manual says will fail (#133).</summary>
public enum DesignRiskKind
{
    /// <summary>A pump with no power line (pp. 5, 7).</summary>
    PumpWithoutPower,
}
