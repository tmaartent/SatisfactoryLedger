using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal abstract class GeneratorGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<GeneratorDto> Generators { get; set; } = [];
}