using System.Text.Json;
using System.Text.Json.Serialization;

using SatisfactoryLedger.Catalog.Contracts;
using SatisfactoryLedger.World.Domain.Foundations;
using SatisfactoryLedger.World.SaveFile;

namespace SatisfactoryLedger.World.Foundations;

internal sealed record FoundationsDocument(bool UnknownToTheCatalog, IReadOnlyList<FoundationClassDocument> Classes)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static FoundationsDocument Create(IReadOnlyList<SavedLightweightPiece> pieces, CatalogFoundations catalog)
    {
        ILookup<string, FoundationPieceDocument> piecesOfClass = pieces.ToLookup(
            piece => piece.ClassName,
            piece => new FoundationPieceDocument(
                piece.Position.X, piece.Position.Y, piece.Position.Z,
                piece.Rotation.X, piece.Rotation.Y, piece.Rotation.Z, piece.Rotation.W),
            StringComparer.Ordinal);

        return new FoundationsDocument(
            UnknownToTheCatalog: pieces.Count > 0 && !catalog.KnowsAny,
            [
                .. catalog.Found.Where(foundation => piecesOfClass.Contains(foundation.Id))
                    .Select(foundation => FoundationClassDocument.From(foundation, piecesOfClass[foundation.Id])),
            ]);
    }

    public (IEnumerable<(FoundationClassDocument OfClass, IEnumerable<(FoundationPieceDocument Piece, int? Slab)> Pieces)> Classes, IReadOnlyList<double> SlabTops) WithSlabs()
    {
        Slabs slabs = ToSlabs();
        return (EachPieceWithIts(slabs.OfEachPiece), [.. slabs.ByNumber.Select(slab => slab.Top)]);
    }

    public Slabs ToSlabs() => Slabs.Of([.. Classes.SelectMany(ofClass => ofClass.ToDomain())]);

    private IEnumerable<(FoundationClassDocument OfClass, IEnumerable<(FoundationPieceDocument Piece, int? Slab)> Pieces)> EachPieceWithIts(IReadOnlyList<int?> slabs)
    {
        int before = 0;
        foreach (FoundationClassDocument ofClass in Classes)
        {
            int first = before;
            yield return (ofClass, ofClass.Pieces.Select((piece, inClass) => (piece, slabs[first + inClass])));
            before += ofClass.Pieces.Count;
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static FoundationsDocument FromJson(string json) =>
        JsonSerializer.Deserialize<FoundationsDocument>(json, Json) ?? throw new JsonException("The foundations of a snapshot can't be empty");
}
