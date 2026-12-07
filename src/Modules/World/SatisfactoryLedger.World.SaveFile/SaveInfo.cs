namespace SatisfactoryLedger.World.SaveFile;

public sealed record SaveInfo(string SessionName, int GameBuild, DateTime SavedAtUtc);