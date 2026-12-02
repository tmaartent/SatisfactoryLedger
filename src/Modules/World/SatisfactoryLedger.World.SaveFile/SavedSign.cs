namespace SatisfactoryLedger.World.SaveFile;

/// <summary>A sign the player put up, with the text on it: it names what stands around it, as a player would point at it.</summary>
public sealed record SavedSign(string Text, SavedPosition Position);
