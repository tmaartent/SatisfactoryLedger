using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class DronePortDto
{
    [JsonPropertyName("ClassName")]
    public string ClassName { get; set; } = string.Empty;

    [JsonPropertyName("mDisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("mTripPowerCost")]
    public string TripPowerCost { get; set; } = string.Empty;

    [JsonPropertyName("mTripPowerPerMeterCost")]
    public string TripPowerPerMeterCost { get; set; } = "0";

    [JsonPropertyName("mStorageSizeX")]
    public string StorageSizeX { get; set; } = "0";

    [JsonPropertyName("mStorageSizeY")]
    public string StorageSizeY { get; set; } = "0";
}
