using System.Text.Json;

using SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

using JsonSerializer = System.Text.Json.JsonSerializer;

namespace SatisfactoryLedger.Catalog.GameData.DocsFile;

internal class SatisfactoryImporter
{
    private static readonly HashSet<string> SupportedNativeClasses =
        JsonSerializerOptions.Default.GetTypeInfo(typeof(GameDataGroupDto))
            .PolymorphismOptions!.DerivedTypes
            .Select(derivedType => (string)derivedType.TypeDiscriminator!)
            .ToHashSet(StringComparer.Ordinal);

    private static List<GameDataGroupDto> DeserializeSupportedGroups(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Expected the game data file to contain a JSON array of groups");
        }

        return
        [
            .. document.RootElement.EnumerateArray()
                .Where(IsSupportedGroup)
                .Select(group => group.Deserialize<GameDataGroupDto>()!),
            FootprintsOf(document.RootElement),
            BuildableNamesOf(document.RootElement)
        ];
    }

    private static FootprintGroupDto FootprintsOf(JsonElement groups)
    {
        var footprints = new FootprintGroupDto();
        foreach (JsonElement group in groups.EnumerateArray())
        {
            if (!group.TryGetProperty("Classes", out JsonElement classes) || classes.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement entry in classes.EnumerateArray())
            {
                if (entry.TryGetProperty("ClassName", out JsonElement className)
                    && entry.TryGetProperty("mClearanceData", out JsonElement clearance)
                    && clearance.ValueKind == JsonValueKind.String
                    && clearance.GetString()!.Contains("IsValid=True", StringComparison.Ordinal))
                {
                    footprints.Classes.Add(new ClearanceDto { ClassName = className.GetString()!, ClearanceData = clearance.GetString()! });
                }
            }
        }

        return footprints;
    }

    private static BuildableNameGroupDto BuildableNamesOf(JsonElement groups)
    {
        var names = new BuildableNameGroupDto();
        foreach (JsonElement group in groups.EnumerateArray())
        {
            if (!group.TryGetProperty("Classes", out JsonElement classes) || classes.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            foreach (JsonElement entry in classes.EnumerateArray())
            {
                if (entry.TryGetProperty("ClassName", out JsonElement className)
                    && className.GetString() is { } name && name.StartsWith("Build_", StringComparison.Ordinal)
                    && entry.TryGetProperty("mDisplayName", out JsonElement displayName)
                    && displayName.GetString() is { Length: > 0 } shown)
                {
                    names.Classes.Add(new BuildableNameDto { ClassName = name, DisplayName = shown });
                }
            }
        }

        return names;
    }

    private static bool IsSupportedGroup(JsonElement group)
    {
        return group.TryGetProperty("NativeClass", out JsonElement nativeClass)
               && SupportedNativeClasses.Contains(nativeClass.GetString() ?? string.Empty);
    }

    private static IEnumerable<T> ToEnumerable<T>(IEnumerator<T> enumerator)
    {
        while (enumerator.MoveNext())
        {
            yield return enumerator.Current;
        }
    }
    
    internal static async Task<List<GameDataGroupDto>> Import(Stream docsFile, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(docsFile, detectEncodingFromByteOrderMarks: true);
        string jsonString = await reader.ReadToEndAsync(cancellationToken);

        List<GameDataGroupDto> dataList = DeserializeSupportedGroups(jsonString);

        var itemGroup = dataList.OfType<ItemGroupDto>().ToList();
        var items = itemGroup
            .SelectMany(dto => dto.Items)
            .ToDictionary(r => r.ClassName, r => r);
        
        var buildingGroup = dataList.OfType<BuildingGroupDto>().ToList();
        var buildings = buildingGroup
            .SelectMany(dto => dto.Buildings)
            .ToDictionary(r => r.ClassName, r => r);
        
        var recipeGroup = dataList.OfType<RecipeGroupDto>().ToList();
        var recipes = recipeGroup.SelectMany(dto => dto.Recipes);

        if (itemGroup.Count == 0 || recipeGroup.Count == 0 || buildingGroup.Count == 0)
        {
            throw new JsonException("Could not parse the required Resource-, Item-, Building- or Recipe-groups in the JSON file");
        }

        foreach (RecipeDto recipe in recipes)
        {
            foreach (RecipeIngredientDto input in recipe.Ingredients)
            {
                input.Item = items.TryGetValue(input.ClassName, out ItemDto? resource)
                    ? resource
                    : throw new JsonException($"Item {input.ClassName} not found");
            }

            foreach (RecipeIngredientDto output in recipe.Products)
            {
                output.Item = items.TryGetValue(output.ClassName, out ItemDto? itemDto)
                    ? itemDto
                    : throw new JsonException($"Item {output.ClassName} not found");
            }

            recipe.RecipeBuilding?.Building = buildings.TryGetValue(recipe.RecipeBuilding.ClassName, out BuildingDto? matchedResource)
                    ? matchedResource
                    : throw new JsonException($"Building  {recipe.RecipeBuilding.ClassName} not found");
        }

        return dataList;
    }

}