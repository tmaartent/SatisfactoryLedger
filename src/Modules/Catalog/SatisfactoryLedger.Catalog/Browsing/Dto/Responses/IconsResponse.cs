namespace SatisfactoryLedger.Catalog.Browsing.Dto.Responses;

internal sealed record IconsResponse(string GameVersion, IReadOnlyList<string> Descriptors);
