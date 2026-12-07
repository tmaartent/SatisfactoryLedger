using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class ExtractorDto
{
    [JsonPropertyName("ClassName")]
    public string ClassName { get; set; } = string.Empty;

    [JsonPropertyName("mDisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("mItemsPerCycle")]
    public string ItemsPerCycle { get; set; } = string.Empty;

    [JsonPropertyName("mExtractCycleTime")]
    public string ExtractCycleTime { get; set; } = string.Empty;

    [JsonPropertyName("mAllowedResourceForms")]
    public string AllowedResourceForms { get; set; } = string.Empty;
}
