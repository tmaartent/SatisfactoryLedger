using SatisfactoryLedger.Catalog.GameData.DocsFile;
using SatisfactoryLedger.Catalog.GameData.DocsFile.Dto;

namespace SatisfactoryLedger.Catalog.Tests;

internal static class DocsFixture
{
    public static async Task<List<GameDataGroupDto>> Import(string path)
    {
        await using FileStream file = File.OpenRead(path);
        return await SatisfactoryImporter.Import(file);
    }
}
