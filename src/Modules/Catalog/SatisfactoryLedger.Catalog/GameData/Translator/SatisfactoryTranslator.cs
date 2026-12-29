using System.Globalization;

using SatisfactoryLedger.Catalog.Domain;
using SatisfactoryLedger.Catalog.Domain.GameObjects;
using SatisfactoryLedger.Catalog.GameData.DocsFile;
using SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

namespace SatisfactoryLedger.Catalog.GameData.Translator;

internal class SatisfactoryTranslator
{
    public static List<Item> TranslateToItems(List<GameDataGroupDto> dataList)
    {
        var itemGroupDto = dataList.OfType<ItemGroupDto>().ToList();
        
        List<Item> items = [];

        itemGroupDto.ForEach(dto => items.AddRange(dto.Items.Select(itemDto =>
            {
                ItemForm itemForm = FormConverter.ToItemForm(itemDto.Form);
                return Item.Create(
                    ItemId.Of(itemDto.ClassName),
                    itemDto.DisplayName,
                    itemForm,
                    dto is ResourceItemGroupDto,
                    StackSizeOf(itemDto.StackSize),
                    itemDto.IsFluid ? ColourOf(itemDto.FluidColor) : null,
                    itemDto.Form == "RF_GAS",
                    EnergyOf(itemDto)
                );
            })
        ));

        return items;
    }

    public static List<Building> TranslateToBuildings(List<GameDataGroupDto> dataList)
    {
        var buildingGroup = dataList.OfType<BuildingGroupDto>().ToList();
        List<BuildingDto> buildingDtos = [.. buildingGroup.SelectMany(dto => dto.Buildings)];

        return
        [
            .. buildingDtos.Select(dto =>
                Building.Create(
                    BuildingId.Of(dto.ClassName),
                    dto.DisplayName,
                    int.Parse(dto.ProductionShardSlotSize, CultureInfo.InvariantCulture)
                )
            )
        ];
    }

    public static List<TransportTier> TranslateToTransportTiers(List<GameDataGroupDto> dataList)
    {
        var beltDtos = dataList.OfType<BeltGroupDto>().SelectMany(dto => dto.Tiers);
        var liftDtos = dataList.OfType<LiftGroupDto>().SelectMany(dto => dto.Tiers);
        var pipeDtos = dataList.OfType<PipeGroupDto>().SelectMany(dto => dto.Tiers);

        return
        [
            .. beltDtos.Select(CreateBeltTransportTier),
            .. liftDtos.Select(CreateBeltTransportTier),
            .. pipeDtos.Select(CreatePipeTransportTier)
        ];
    }

    private static TransportTier CreatePipeTransportTier(PipeDto pipeDto)
    {
        return TransportTier.Create(
            TransportTierId.Of(pipeDto.ClassName),
            pipeDto.DisplayName,
            ConvertFlowLimit(pipeDto.FlowLimit),
            TransportForm.Pipe
        );
    }

    private static TransportTier CreateBeltTransportTier(BeltDto beltDto)
    {
        return TransportTier.Create(
            TransportTierId.Of(beltDto.ClassName),
            beltDto.DisplayName,
            ConvertSpeed(beltDto.Speed),
            TransportForm.Belt
        );
    }

    public static List<Recipe> TranslateToRecipes(List<GameDataGroupDto> dataList)
    {
        var recipeGroupDtos = dataList.OfType<RecipeGroupDto>().ToList();
        List<RecipeDto> recipeDtos = [.. recipeGroupDtos.SelectMany(dto => dto.Recipes)];
        var itemGroupDtos = dataList.OfType<ItemGroupDto>().ToList();
        Dictionary<string, ItemDto> itemLookup = itemGroupDtos.SelectMany(dto => dto.Items)
            .ToDictionary(dto => dto.ClassName, dto => dto);

        return
        [
            .. recipeDtos.Select(recipeDto =>
                Recipe.Create(
                    RecipeId.Of(recipeDto.ClassName),
                    recipeDto.DisplayName,
                    BuildingId.Of(recipeDto.RecipeBuilding!.ClassName),
                    ParseGameDecimal(recipeDto.ManufactoringDuration),
                    [
                        .. recipeDto.Ingredients.Select(ingredientDto =>
                            itemLookup.TryGetValue(ingredientDto.ClassName, out var item)
                                ? RecipeIngredient.Of(
                                    ItemId.Of(ingredientDto.ClassName),
                                    item.IsFluid ? (decimal)ingredientDto.Amount / 1000 : ingredientDto.Amount
                                )
                                : throw new KeyNotFoundException($"Key {ingredientDto.ClassName} not found"))
                    ],
                    [
                        .. recipeDto.Products.Select(productDto =>
                            itemLookup.TryGetValue(productDto.ClassName, out var item)
                                ? RecipeIngredient.Of(
                                    ItemId.Of(productDto.ClassName),
                                    item.IsFluid ? (decimal)productDto.Amount / 1000 : productDto.Amount
                                )
                                : throw new KeyNotFoundException($"Key {productDto.ClassName} not found"))
                    ],
                    recipeDto.ClassName.Contains("Alternate", StringComparison.InvariantCulture)
                )
            )
        ];
    }

    public static List<Extractor> TranslateToExtractors(List<GameDataGroupDto> dataList)
    {
        return
        [
            .. dataList.OfType<ExtractorGroupDto>().SelectMany(dto => dto.Extractors).Select(dto =>
            {
                string firstForm = dto.AllowedResourceForms.Trim('(', ')').Split(',')[0];
                ItemForm form = FormConverter.ToItemForm(firstForm);
                decimal itemsPerCycle = ParseGameDecimal(dto.ItemsPerCycle);

                return Extractor.Create(
                    ExtractorId.Of(dto.ClassName),
                    dto.DisplayName,
                    form,
                    form == ItemForm.Fluid ? itemsPerCycle / 1000 : itemsPerCycle,
                    ParseGameDecimal(dto.ExtractCycleTime));
            })
        ];
    }

    public static List<Generator> TranslateToGenerators(List<GameDataGroupDto> dataList)
    {
        Dictionary<string, ItemDto> items = dataList.OfType<ItemGroupDto>().SelectMany(dto => dto.Items)
            .GroupBy(item => item.ClassName, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        static ItemId? ItemOrNone(string className) => string.IsNullOrWhiteSpace(className) ? null : ItemId.Of(className);

        return
        [
            .. dataList.OfType<GeneratorGroupDto>().SelectMany(dto => dto.Generators).Select(dto => Generator.Create(
                GeneratorId.Of(dto.ClassName),
                dto.DisplayName,
                ParseGameDecimal(dto.PowerProduction),
                ParseGameDecimal(dto.SupplementalToPowerRatio),
                [
                    .. dto.Fuels
                        .Where(fuel => items.TryGetValue(fuel.FuelClass, out ItemDto? item) && EnergyOf(item) > 0)
                        .Select(fuel => new GeneratorFuel(
                            ItemId.Of(fuel.FuelClass),
                            EnergyOf(items[fuel.FuelClass]),
                            ItemOrNone(fuel.SupplementalResourceClass),
                            ItemOrNone(fuel.Byproduct),
                            string.IsNullOrWhiteSpace(fuel.ByproductAmount) ? 0 : ParseGameDecimal(fuel.ByproductAmount)))
                ]))
        ];
    }

    public static List<DronePort> TranslateToDronePorts(List<GameDataGroupDto> dataList)
    {
        List<DroneFuel> fuels =
        [
            .. dataList.OfType<ItemGroupDto>().SelectMany(dto => dto.Items)
                .DistinctBy(item => item.ClassName, StringComparer.Ordinal)
                .Where(item => !item.IsFluid && EnergyOf(item) > 0)
                .OrderBy(item => item.ClassName, StringComparer.Ordinal)
                .Select(item => (Item: item, Fuel: ItemId.Of(item.ClassName)))
                .Select(fuel => new DroneFuel(fuel.Fuel, EnergyOf(fuel.Item), SpeedsInTheDronesBlueprint.Of(fuel.Fuel)))
        ];

        return
        [
            .. dataList.OfType<DronePortGroupDto>().SelectMany(dto => dto.DronePorts).Select(dto => DronePort.Create(
                DronePortId.Of(dto.ClassName),
                dto.DisplayName,
                ParseGameDecimal(dto.TripPowerCost),
                ParseGameDecimal(dto.TripPowerPerMeterCost),
                fuels))
        ];
    }

    public static List<Pump> TranslateToPumps(List<GameDataGroupDto> dataList)
    {
        return
        [
            .. dataList.OfType<PumpGroupDto>().SelectMany(dto => dto.Pumps)
                .Where(dto => ParseGameDecimal(dto.DesignPressure) > 0)
                .DistinctBy(dto => dto.ClassName, StringComparer.Ordinal)
                .Select(dto => Pump.Create(PumpId.Of(dto.ClassName), dto.DisplayName, ParseGameDecimal(dto.DesignPressure)))
        ];
    }

    public static List<Foundation> TranslateToFoundations(List<GameDataGroupDto> dataList)
    {
        IEnumerable<(FoundationDto Dto, FoundationShape Shape)> flatOrCorner = dataList.OfType<FoundationGroupDto>()
            .SelectMany(group => group.Foundations)
            .Select(dto => (dto, FoundationShapes.Of(dto)));
        IEnumerable<(FoundationDto Dto, FoundationShape Shape)> ramps = dataList.OfType<RampGroupDto>()
            .SelectMany(group => group.Ramps)
            .Where(dto => dto.IsRoof != "True")
            .Select(dto => ((FoundationDto)dto, FoundationShapes.Of(dto)));

        return
        [
            .. flatOrCorner.Concat(ramps)
                .DistinctBy(foundation => foundation.Dto.ClassName, StringComparer.Ordinal)
                .Select(foundation => (foundation.Dto.ClassName, foundation.Shape, Box: ClearanceDataParser.Parse(foundation.Dto.ClearanceData).FirstOrDefault()?.Volume))
                .Where(foundation => foundation.Box is not null)
                .Select(foundation => Foundation.Create(
                    FoundationId.Of(foundation.ClassName),
                    foundation.Shape,
                    foundation.Box!.MaxX - foundation.Box.MinX,
                    foundation.Box.MaxY - foundation.Box.MinY,
                    foundation.Box.MaxZ - foundation.Box.MinZ))
        ];
    }

    private static decimal EnergyOf(ItemDto item) =>
        ParseGameDecimal(item.EnergyValue) * (item.IsFluid ? 1000 : 1);

    private static int StackSizeOf(string stackSize) => stackSize switch
    {
        "SS_ONE" => 1,
        "SS_SMALL" => 50,
        "SS_MEDIUM" => 100,
        "SS_BIG" => 200,
        "SS_HUGE" => 500,
        _ => 0,
    };

    private static string? ColourOf(string colour)
    {
        Dictionary<string, int> channels = colour.Trim('(', ')').Split(',')
            .Select(part => part.Split('='))
            .Where(pair => pair.Length == 2 && int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .ToDictionary(pair => pair[0].Trim(), pair => int.Parse(pair[1], CultureInfo.InvariantCulture));
        return channels.TryGetValue("R", out int r) && channels.TryGetValue("G", out int g) && channels.TryGetValue("B", out int b)
            ? string.Create(CultureInfo.InvariantCulture, $"#{r:x2}{g:x2}{b:x2}")
            : null;
    }

    public static List<Storage> TranslateToStorages(List<GameDataGroupDto> dataList)
    {
        static int Times(string x, string y) => int.Parse(x, CultureInfo.InvariantCulture) * int.Parse(y, CultureInfo.InvariantCulture);
        static bool HoldsFluidStacks(StorageDto dto) =>
            ParseGameDecimal(dto.FluidStackSizeMultiplier) > 1 || dto.IsFluidStorageInventory.Equals("True", StringComparison.OrdinalIgnoreCase);

        IEnumerable<Storage> Slots<TGroup>(Func<TGroup, IEnumerable<StorageDto>> classes, Func<StorageDto, int> slots) =>
            dataList.OfType<TGroup>().SelectMany(classes).Where(dto => !HoldsFluidStacks(dto))
                .Select(dto => Storage.Create(StorageId.Of(dto.ClassName), dto.DisplayName, slots(dto), 0));

        return
        [
            .. Slots<StorageContainerGroupDto>(group => group.Storages, dto => Times(dto.InventorySizeX, dto.InventorySizeY))
                .Concat(Slots<DepotUploaderGroupDto>(group => group.Storages, dto => Times(dto.InventorySizeX, dto.InventorySizeY)))
                .Concat(Slots<FreightPlatformGroupDto>(group => group.Storages, dto => Times(dto.StorageSizeX, dto.StorageSizeY)))
                .Concat(Slots<TruckStationGroupDto>(group => group.Storages, dto => int.Parse(dto.StorageInventorySize, CultureInfo.InvariantCulture)))
                .Concat(dataList.OfType<DronePortGroupDto>().SelectMany(group => group.DronePorts)
                    .Select(dto => Storage.Create(StorageId.Of(dto.ClassName), dto.DisplayName, Times(dto.StorageSizeX, dto.StorageSizeY), 0)))
                .Concat(dataList.OfType<FluidBufferGroupDto>().SelectMany(group => group.Storages)
                    .Select(dto => Storage.Create(StorageId.Of(dto.ClassName), dto.DisplayName, 0, ParseGameDecimal(dto.StorageCapacity))))
                .DistinctBy(storage => storage.Id)
        ];
    }

    public static List<Buildable> TranslateToBuildables(List<GameDataGroupDto> dataList)
    {
        return
        [
            .. dataList.OfType<BuildableNameGroupDto>().SelectMany(dto => dto.Classes)
                .DistinctBy(dto => dto.ClassName, StringComparer.Ordinal)
                .Select(dto => Buildable.Create(BuildableId.Of(dto.ClassName), dto.DisplayName))
        ];
    }

    public static List<Footprint> TranslateToFootprints(List<GameDataGroupDto> dataList)
    {
        return
        [
            .. dataList.OfType<FootprintGroupDto>().SelectMany(dto => dto.Classes)
                .DistinctBy(dto => dto.ClassName, StringComparer.Ordinal)
                .Select(dto => (dto.ClassName, Boxes: ClearanceDataParser.Parse(dto.ClearanceData)))
                .Where(building => building.Boxes.Count > 0)
                .Select(building => Footprint.Around(FootprintId.Of(building.ClassName), building.Boxes))
        ];
    }

    private static decimal ParseGameDecimal(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture) / 1.000000000000000000000000000000000m;
    }

    private static int ConvertSpeed(string argSpeed)
    {
        decimal rawSpeed = decimal.Parse(argSpeed, CultureInfo.InvariantCulture);
        return (int)rawSpeed / 2;
    }
    
    private static int ConvertFlowLimit(string argFlowLimit)
    {
        return (int)decimal.Parse(argFlowLimit, CultureInfo.InvariantCulture) * 60;
    }
}