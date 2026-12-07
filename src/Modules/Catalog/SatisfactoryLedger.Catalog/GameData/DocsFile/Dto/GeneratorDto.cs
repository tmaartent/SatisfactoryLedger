using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class GeneratorDto
{
    [JsonPropertyName("ClassName")]
    public string ClassName { get; set; } = string.Empty;

    [JsonPropertyName("mDisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("mPowerProduction")]
    public string PowerProduction { get; set; } = string.Empty;

    [JsonPropertyName("mSupplementalToPowerRatio")]
    public string SupplementalToPowerRatio { get; set; } = "0";

    [JsonPropertyName("mFuel")]
    public List<GeneratorFuelDto> Fuels { get; set; } = [];
}