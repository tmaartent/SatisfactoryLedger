using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class DronePortGroupDto : GameDataGroupDto
{
    [JsonPropertyName("Classes")]
    public List<DronePortDto> DronePorts { get; set; } = [];
}