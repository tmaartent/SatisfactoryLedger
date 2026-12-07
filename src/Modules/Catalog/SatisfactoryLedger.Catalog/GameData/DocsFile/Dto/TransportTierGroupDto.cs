using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class TransportTierGroupDto<TTier> : GameDataGroupDto
    where TTier : TransportTierDto
{
    [JsonPropertyName("Classes")]
    public List<TTier> Tiers { get; set; } = [];
}
