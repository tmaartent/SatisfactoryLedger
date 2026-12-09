using SatisfactoryLedger.World.Domain.Rails;

namespace SatisfactoryLedger.World.SaveFile;

internal static class RailClasses
{
    private const string TrackConnectionPort = "TrackConnection";

    public static bool IsTrack(string className) => className is "Build_RailroadTrack_C" or "Build_RailroadTrackIntegrated_C";

    public static SignalKind? SignalKindOf(string className) => className switch
    {
        "Build_RailroadBlockSignal_C" => SignalKind.Block,
        "Build_RailroadPathSignal_C" => SignalKind.Path,
        _ => null,
    };

    public static bool IsTrainStation(string className) => className == "Build_TrainStation_C";

    public static bool IsTrainStationIdentifier(string className) => className == "FGTrainStationIdentifier";

    public static bool IsBufferStop(string className) => className == "Build_RailroadEndStop_C";

    public static PlatformKind? PlatformKindOf(string className) => className switch
    {
        "Build_TrainDockingStation_C" => PlatformKind.Freight,
        "Build_TrainDockingStationLiquid_C" => PlatformKind.Fluid,
        "Build_TrainPlatformEmpty_C" or "Build_TrainPlatformEmpty_02_C" => PlatformKind.Empty,
        _ => null,
    };

    public static bool IsTrain(string className) => className is "BP_Train_C" or "FGTrain";

    public static VehicleKind? VehicleKindOf(string className) => className switch
    {
        "BP_Locomotive_C" => VehicleKind.Locomotive,
        "BP_FreightWagon_C" => VehicleKind.FreightWagon,
        _ => null,
    };

    public static bool IsPlatformConnection(string className) => className == "FGTrainPlatformConnection";

    public static bool IsTrackConnection(string className) => className == "FGRailroadTrackConnectionComponent";

    public static int? TrackEndIndexOf(string portName) =>
        portName.StartsWith(TrackConnectionPort, StringComparison.Ordinal) && int.TryParse(portName[TrackConnectionPort.Length..], out int index)
            ? index
            : null;
}
