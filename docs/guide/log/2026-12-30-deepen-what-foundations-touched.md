# What the foundations spec touched, deepened (#549)

**Kind:** other

The closing ticket of spec #544. It went through the shortcuts of the spec's four step logs and its diff against `origin/main`. Nothing changes for the player.

## What was built

- **The Catalog says which way a foundation slopes.** `FoundationClassDocument` in World worked that out from the names of the Catalog's shapes, while #544 gives it to the Catalog. `Foundation.Slope` now stands beside `Top`, `CatalogFoundation` carries it, and a snapshot stores it with the class. World only copies it into the slab rule.
- **The foundations document gives each piece with its slab.** `SlabOfEachPiece` gave a bare list of numbers, and the answer counted along to find which one belonged to which piece. `FoundationsDocument.WithSlabs()` hides that order. The factories answer of the floors spec needs the same thing.
- **One web module knows how long a side meets its neighbour whole.** The roof plan and the solids each halved a longer side by a length exported from `meeting.ts`. `partsThatMeet` now gives the parts, and the length is private.
- **`scripts/agent/owner-world.sh`** holds what `owner-times.sh` and `owner-counts.sh` had twice: asking an explicit test about a save, and what a failure prints.

## Measured on the owner's world

With `scripts/agent/owner-times.sh`, on the same copy of the save (the owner's permission), the median of 15:

| | Before | After |
|---|---|---|
| Map answer | 1,868 ms | 1,893 ms |
| Foundations answer | 721 ms | 729 ms |
| Slabs alone | 337 ms | 334 ms |

The differences are far within the spread of one run (the foundations answer took 646 to 960 ms). The sizes are the same, and so are the counts: 93,005 pieces, 8,930 slabs, 3,846 pieces without one.

## .NET points

- **`yield return` makes the method lazy,** like a Java `Stream`: `WithSlabs()` works out the slabs only when somebody loops over it, and again for every loop. Its one caller loops once.
- **A lambda captures the variable, not its value.** The offset in `WithSlabs()` is copied into a local of the loop (`first`) before the lambda uses it, since `before` moves on. Java refuses this at compile time: a captured local must be effectively final.

## Design

- **Owners, as #544 names them:** the save reader reads the pieces, the Catalog has size, slope and shape, `Slabs.Of` has the slabs, and `foundations.ts` in the web app has what is drawn. The map layer and the 3D layer hold colours, strengths, cuts and the timing of the drawing, and no rule about foundations.
- **Interfaces that changed:** `CatalogFoundation` has one more property. `FoundationsDocument` has `WithSlabs` in place of `SlabOfEachPiece`. The interfaces of `Slabs` and the web module didn't change.
- **Deletion test:** without `partsThatMeet` the length and the halving go back to two callers. Without `owner-world.sh` some ten lines go back to two scripts.

## The spec's shortcuts

| Shortcut | From | Now |
|---|---|---|
| The stored `Top` has no reader | #545 | Done in #546 |
| A quarter pipe is a box, stairs have no steps | #547 | Done in #548 |
| `owner-times.sh` and `owner-counts.sh` are alike | #546, #547 | Done here: `owner-world.sh` |
| The Contracts repeat the Catalog's enums, and `FoundationTop` exists three times | #545, #546 | Carded (1) |
| `Slabs.Of` gives a number per piece, not slabs with a height and an outline | #546 | Carded (2) |
| Faces that meet in part stay | #548 | Carded (3) |
| The solids of an area are made in one go | #548 | Carded (4) |
| The 5 cm is in the domain and in the web app | #547 | Carded (5) |

## Cards for the next architecture review

1. **Enums repeated across the modules.** `FoundationShape` exists twice, `FoundationTop` and now `FoundationSlope` three times, matched by name. That is the price of modules that don't share types. Worth a look only if a fourth such enum comes.
2. **`Slabs.Of` answers with slabs.** The floors spec needs a slab's height and outline. It should widen this interface in its first slab ticket; a member nobody calls yet isn't allowed in `src/`.
3. **Walls cut to what is left** where a thin foundation lies beside a thick one. It earns its keep if floors show the inside of slabs.
4. **Solids made in slices,** as the map does. About 0.1 seconds for 400 by 400 m today, so only if larger areas stutter.
5. **The 5 cm in two places.** In the web app it only chooses which lines are left out. It would go if the answer said which sides are a slab's edge, which makes the answer larger.

## Shortcuts

None new.

## Technical choices to overrule

- **The slope is stored with the snapshot,** like the shape and the top. A snapshot imported from this spec's branch before this ticket lacks it, and its ramps can get a wrong slab or none until the save is imported again. No released version wrote such a snapshot.
- **`Foundation.Slope` of an inverted ramp is the slope underneath,** which only counts when the piece is upside down. That is how the slab rule already used it.

## Tests

- *A_ramp_has_the_slab_at_the_foot_of_its_shape* in `SnapshotFoundationsTests` asked two things. Which way each shape slopes is now asked of the Catalog: *A_ramp_upright_or_inverted_slopes_down_the_way_its_shape_faces* in `FoundationTests`, with the inverted ramps added. That the slab at the foot is found stays, as *A_ramp_has_the_slab_at_the_foot_of_its_slope*.
