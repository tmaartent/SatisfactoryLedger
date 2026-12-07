using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal abstract class ExtractorGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<ExtractorDto> Extractors { get; set; } = [];
}