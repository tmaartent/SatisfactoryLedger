using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class PumpGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<PumpDto> Pumps { get; set; } = [];
}
