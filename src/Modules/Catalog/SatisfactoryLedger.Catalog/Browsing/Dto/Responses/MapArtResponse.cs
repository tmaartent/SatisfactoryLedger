namespace SatisfactoryLedger.Catalog.Browsing.Dto.Responses;

internal sealed record MapArtResponse(string GameVersion, double X0, double Y0, double X1, double Y1, IReadOnlyList<MapArtTileResponse> Tiles);
