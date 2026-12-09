namespace SatisfactoryLedger.World.SaveFile;

internal static class RailClasses
{
    private const string TrackConnectionPort = "TrackConnection";

    public static bool IsTrack(string className) => className is "Build_RailroadTrack_C" or "Build_RailroadTrackIntegrated_C";

    public static bool IsTrackConnection(string className) => className == "FGRailroadTrackConnectionComponent";

    public static int? TrackEndIndexOf(string portName) =>
        portName.StartsWith(TrackConnectionPort, StringComparison.Ordinal) && int.TryParse(portName[TrackConnectionPort.Length..], out int index)
            ? index
            : null;
}
