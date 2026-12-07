namespace SatisfactoryLedger.World.DesignRisks;

/// <summary>Where a design risk's piece stands, in metres (#133): the game's map coordinates, not its centimetres.</summary>
internal sealed record DesignRiskPosition(double X, double Y, double Z);
