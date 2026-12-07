using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

internal class StorageDto
{
    [JsonPropertyName("ClassName")]
    public string ClassName { get; set; } = string.Empty;

    [JsonPropertyName("mDisplayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("mInventorySizeX")]
    public string InventorySizeX { get; set; } = "0";

    [JsonPropertyName("mInventorySizeY")]
    public string InventorySizeY { get; set; } = "0";

    [JsonPropertyName("mStorageSizeX")]
    public string StorageSizeX { get; set; } = "0";

    [JsonPropertyName("mStorageSizeY")]
    public string StorageSizeY { get; set; } = "0";

    [JsonPropertyName("mStorageInventorySize")]
    public string StorageInventorySize { get; set; } = "0";

    [JsonPropertyName("mStorageCapacity")]
    public string StorageCapacity { get; set; } = "0";

    [JsonPropertyName("mIsFluidStorageInventory")]
    public string IsFluidStorageInventory { get; set; } = "False";

    [JsonPropertyName("mFluidStackSizeMultiplier")]
    public string FluidStackSizeMultiplier { get; set; } = "1";
}
