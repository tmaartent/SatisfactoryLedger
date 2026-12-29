using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class FoundationGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<FoundationDto> Foundations { get; set; } = [];
}
