namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>Where a secondary output comes into its junction against another source (#130, as amended 2026-12-03).</summary>
public enum SecondaryOutputPlacement
{
    /// <summary>Higher: it backs up as soon as the other source can meet the demand on its own.</summary>
    ComesLast,

    /// <summary>Level: the junction shares evenly, and it backs up when it makes more than its share.</summary>
    SharesEvenly,
}
