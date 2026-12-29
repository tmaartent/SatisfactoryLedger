using System.Text.Json.Serialization;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "NativeClass")]
[JsonDerivedType(typeof(ResourceItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGResourceDescriptor'")]
[JsonDerivedType(typeof(ItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGItemDescriptor'")]
[JsonDerivedType(typeof(BiomassItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGItemDescriptorBiomass'")]
[JsonDerivedType(typeof(AmmoTypeProjectileItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGAmmoTypeProjectile'")]
[JsonDerivedType(typeof(AmmoTypeInstantHitItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGAmmoTypeInstantHit'")]
[JsonDerivedType(typeof(AmmoTypeSpreadshotItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGAmmoTypeSpreadshot'")]
[JsonDerivedType(typeof(PowerShardItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGPowerShardDescriptor'")]
[JsonDerivedType(typeof(NuclearFuelItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGItemDescriptorNuclearFuel'")]
[JsonDerivedType(typeof(PowerBoosterFuelItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGItemDescriptorPowerBoosterFuel'")]
[JsonDerivedType(typeof(EquipmentItemGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGEquipmentDescriptor'")]
[JsonDerivedType(typeof(RecipeGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGRecipe'")]
[JsonDerivedType(typeof(BuildingGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableManufacturer'")]
[JsonDerivedType(typeof(VariablePowerBuildingGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableManufacturerVariablePower'")]
[JsonDerivedType(typeof(BeltGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableConveyorBelt'")]
[JsonDerivedType(typeof(PipeGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildablePipeline'")]
[JsonDerivedType(typeof(LiftGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableConveyorLift'")]
[JsonDerivedType(typeof(ResourceExtractorGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableResourceExtractor'")]
[JsonDerivedType(typeof(WaterPumpGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableWaterPump'")]
[JsonDerivedType(typeof(FrackingExtractorGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableFrackingExtractor'")]
[JsonDerivedType(typeof(FuelGeneratorGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableGeneratorFuel'")]
[JsonDerivedType(typeof(NuclearGeneratorGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableGeneratorNuclear'")]
[JsonDerivedType(typeof(DronePortGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableDroneStation'")]
[JsonDerivedType(typeof(StorageContainerGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableStorage'")]
[JsonDerivedType(typeof(FluidBufferGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildablePipeReservoir'")]
[JsonDerivedType(typeof(FreightPlatformGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableTrainPlatformCargo'")]
[JsonDerivedType(typeof(TruckStationGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableDockingStation'")]
[JsonDerivedType(typeof(PumpGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildablePipelinePump'")]
[JsonDerivedType(typeof(FoundationGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableFoundationLightweight'")]
[JsonDerivedType(typeof(RampGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGBuildableRampLightweight'")]
[JsonDerivedType(typeof(DepotUploaderGroupDto), typeDiscriminator: "/Script/CoreUObject.Class'/Script/FactoryGame.FGCentralStorageContainer'")]
internal class GameDataGroupDto
{
    
}