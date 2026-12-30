using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

using SatisfactoryLedger.World.Persistence;

namespace SatisfactoryLedger.World.Foundations;

internal static class FoundationEndpoints
{
    public static RouteGroupBuilder MapFoundationEndpoints(this RouteGroupBuilder world)
    {
        world.MapGet("/snapshots/{id:guid}/foundations", GetAsync)
            .WithName("GetFoundations")
            .WithSummary("The foundations and ramps of a snapshot: their shapes, where each piece lies, and its slab")
            .WithDescription("Positions and sizes are in the game's units (centimetres); a piece's position is the middle of its box. "
                + "Shapes and rotations are listed once each: a piece names its shape and its rotation by their place in those lists, counted from 0. "
                + "A rotation is the whole one, as a quaternion. A shape's size is along the piece's own axes, before it is turned; its rise is how far its slope climbs, 0 without one. "
                + "A piece's slab is the one it is part of, or for a ramp the one it goes with (BR-W15): a number that means something within this snapshot only, counted from 0. "
                + "It is null for a quarter pipe, and for a ramp that no slab meets. Who owns a slab isn't told. "
                + "The slab tops are the height of each slab, by its number: the lowest level top in it, whatever ramps go with it. "
                + "Walls, pillars, beams and roof pieces are left out, and so is a piece whose class the Catalog didn't know at the import. "
                + "The status says whether the snapshot holds its foundations: held (an empty list is a world without any), "
                + "olderSnapshot (imported before foundations were read: import the save again), "
                + "or unknownToTheCatalog (the Catalog knew no foundations at the import: import the game data, then the save again).");

        return world;
    }

    private static async Task<Results<Ok<FoundationsResponse>, NotFound>> GetAsync(Guid id, WorldDbContext db, CancellationToken cancellationToken)
    {
        var found = await db.Snapshots.AsNoTracking()
            .Where(snapshot => snapshot.Id == id)
            .Select(snapshot => new { snapshot.Foundations })
            .SingleOrDefaultAsync(cancellationToken);

        return found is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(FoundationsResponse.For(found.Foundations is null ? null : FoundationsDocument.FromJson(found.Foundations)));
    }
}
