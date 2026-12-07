namespace SatisfactoryLedger.World.Domain.Pipes;

/// <summary>Which head lift a reach is estimated at (BR-A22, #129).</summary>
public enum HeadLiftAt
{
    /// <summary>Up to the design head lift fluid flows.</summary>
    Design,

    /// <summary>10 % above it: past the max head lift fluid doesn't flow. Between the two it's near the limit.</summary>
    Max,
}
