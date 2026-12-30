using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class RampGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<RampDto> Ramps { get; set; } = [];
}
