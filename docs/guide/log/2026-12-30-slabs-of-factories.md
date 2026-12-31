# Slabs belong to factories (#553)

**Kind:** feature

A slab now belongs to a factory by the rule of BR-W15. In 3D its outer edge has the factory's colour, in a factory view and in a drawn area. On the map a highlighted factory's own slabs are less faint, with a wider edge in its colour. Without a highlight the map is as it was.

## What was built

- **The slab function answers with slabs** (own `refactor:` commit): `Slabs.Of` gives `Slab`s, each with its top and its parts, next to the slab of each piece.
- **`Slabs.OwnersAmong(machines)`** gives the factory of each slab, or none. A `StandingMachine` is a factory, a footprint on the ground and the height of its feet. The work is in `SlabOwners`; `PartsByGround` finds the parts at a place and `GroundCovered` says how much ground two of them share.
- **The factories answer has `slabs` per factory,** by the numbers the foundations answer uses. Worked out on each request, in `SlabsOfFactories`, so an edited factory is right without an import. Only this endpoint and the foundations endpoint read the `Foundations` column, and this one only when the world has factories. A snapshot without foundations gives none. The foundations and map answers didn't change.
- **3D:** all edges are still one line object, now with a colour per corner (`foundations-in-the-scene.ts`). Other colours don't rebuild the slabs.
- **Map:** the own slabs are on a second canvas above the others (`foundations-on-the-map.ts`). A highlight repaints from the shapes already made; it never starts the drawing over.
- **BR-W15** has the rule for a flight of ramps with slabs at two feet.

**Tests.** `OwnersOfSlabsTests` has a test per sentence of the rule, and one that shuffles the pieces and machines. The API test defines a factory of one Packager in the Pipe Test World, reads its two slabs, edits it to another Packager and reads the other two. The page tests in `foundations.spec.ts` take `slabs-of-a-highlighted-factory` and `slabs-of-two-factories-in-3d`, on all four devices.

**Answers made by hand:** the recorded Pipe Test World has no factories, so those two page tests give it two, each with a roof of twelve foundations over its Packager. In `web/e2e/fixtures/api.json`, Iron Plates got `"slabs": []`: it stands on its ground slab. Recording anew would have needed the AppHost.

**Time.** On a copy of the owner's save (93,005 foundations, 8,930 slabs, 2,854 machines, all of them given to made-up factories) the factories answer gets about 0.9 s slower: 0.14 s to read the foundations and 0.74 s for the slabs and their owners, of which the slabs alone are 0.45 s. The query itself isn't in that. The limit is 1 s; #554 measures the whole answer.

## .NET points worth noticing

- **An internal constructor on a public class:** `Slab` is public with `Top`, but only the domain can make one or see its `Parts`. In Java that is a public class with a package-private constructor, with the assembly in the place of the package.
- **`yield return` instead of `Distinct()`:** a part lies in several cells of the grid, so a search finds it more than once. `Distinct()` hashed every record found; now a part counts only in the first cell both cover. That took a quarter off the time.
- **`Index()`** pairs each element with its place (primer, *Backend*).

## Design

- **Owner of the concept:** `Slabs`, in the World domain. Its interface grew by one method, which hides standing on, standing below, lying on and the grid.
- **`FootprintDocument.CornersAt`** turns a footprint. `WorldArrangement` did that by itself and now asks it too.
- **Deletion test:** without `SlabsOfFactories`, `FactoryTraces` would have to know footprints, foundations and the numbers of slabs.

## Shortcuts

- **A foundation counts as the outline of its flat top,** also a corner extension, whose real shape is smaller. The deep version is a real outline per shape in the domain; the web has those shapes. Now a machine beside the missing corner counts as on or under it.
- **The slabs are worked out anew on each request,** by the foundations and the factories endpoint both. The deep version stores them with the snapshot. Not now: it needs a migration, and the time stays within the limit.

## For the owner to decide

- **A loose foundation on a roof takes the roof from its factory.** BR-W15 says a slab without machines belongs to whatever the slab lying on it belongs to, so also to none. In the Pipe Test World one foundation on a two-foundation roof, with no machine under it, leaves the roof in no factory.
- **Several slabs lying on one:** the rule doesn't say which decides. Now it is the one over most of its foundations, and at a tie the lowest.

## Technical choices to overrule

- **"Partly" on or under is more than 5 cm** of shared ground, and feet within 5 cm of a top rest on it: the 5 cm of BR-W15.
- **One slab lies directly on another** when they share more than 30 cm both ways and at most 5 cm of height is between them.
- **Feet inside the thickness of a slab** count as below it.
- **A machine of two factories** counts for the oldest, its owner (BR-W5).
- **A building without a footprint** counts as 2 x 2 m, as the web draws it.
- **On the map, own slabs lie above all others,** also where another slab is higher, at 80% strength against 50%, with an edge of 3 pixels against 1.
- **A highlight by status** lights no slabs.
