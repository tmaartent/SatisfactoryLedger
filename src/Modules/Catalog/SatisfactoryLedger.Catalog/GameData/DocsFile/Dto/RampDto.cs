using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class RampDto : FoundationDto
{
    [JsonPropertyName("mIsRoof")]
    public string IsRoof { get; set; } = "False";

    [JsonPropertyName("mIsInverted")]
    public string IsInverted { get; set; } = "False";

    [JsonPropertyName("mIsDoubleRamp")]
    public string IsDoubleRamp { get; set; } = "False";
}
