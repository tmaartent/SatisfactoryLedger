using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class GeneratorFuelDto
{
    [JsonPropertyName("mFuelClass")]
    public string FuelClass { get; set; } = string.Empty;

    [JsonPropertyName("mSupplementalResourceClass")]
    public string SupplementalResourceClass { get; set; } = string.Empty;

    [JsonPropertyName("mByproduct")]
    public string Byproduct { get; set; } = string.Empty;

    [JsonPropertyName("mByproductAmount")]
    public string ByproductAmount { get; set; } = string.Empty;
}