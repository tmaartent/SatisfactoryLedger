# The API answers a snapshot's foundations (#545)

**Kind:** feature

A new answer, `GET /snapshots/{id}/foundations`, gives every foundation and ramp of a save. Slabs come in #546, the drawing in #547 and #548.

## What was built

- **Before it, in a commit of its own:** `StoreResultHandler` asks `AnyAsync` whether the snapshot exists. It used to load the whole row, which now also holds the foundations.
- **The save reader:** `LightweightPiecesFromSave` reads the class, position and whole rotation of each piece from the lightweight buildable subsystem, into `SavedWorld.LightweightPieces`. A piece without a recipe is a removed one and is skipped. Walls, pillars and beams are in there too, so the name doesn't promise foundations.
- **The Catalog:** a `Foundation` entry per class, with its size, its shape and what follows from the shape: a flat top, a slope or neither, and the rise. `FoundationShapes` reads the shape from the Docs file's native class, its flags and the class name. Roofs are left out. The fixture gives 215 foundations. `GetFoundationsAsync` also says whether the Catalog knows any foundation at all.
- **Storing:** `world.snapshots` gets the column `foundations` (jsonb, null for a snapshot from before this), written by `FoundationsDocument`: per class its size and shape once, with its pieces unrounded.
- **The answer:** `FoundationsResponse`:

```json
{
  "status": "held",
  "shapes": [{ "shape": "ramp", "sizeX": 800, "sizeY": 800, "height": 200, "rise": 200 }],
  "rotations": [{ "x": 0, "y": 0, "z": 0.70711, "w": 0.70711 }],
  "pieces": [{ "shape": 0, "x": 256000, "y": -198400, "z": 3500, "rotation": 0 }]
}
```

The status is `held`, `olderSnapshot` or `unknownToTheCatalog`. #546 adds a slab number to each piece.

**After this, the owner has to import the game data again, and then the save,** to have foundations. Older snapshots stay as they are.

## .NET points worth noticing

- `AnyAsync(…)` becomes `SELECT EXISTS (…)`, the job of Spring Data's `existsById`. `FindAsync` is `EntityManager.find`: it loads every column.
- A nullable `string?` property gives `AddColumn(…, nullable: true)`, so existing rows get `NULL` without a backfill. The query projects one column with an anonymous type, `Select(snapshot => new { snapshot.Foundations })`: null then means no snapshot, and a null inside it an older one.
- `ToLookup` is Guava's `ListMultimap`: it groups the pieces by class in one pass.
- A record as a dictionary key has value equality out of the box, as a Java record does: that is how `NumberedOnce` lists each shape and rotation once.
- Two quirks went into the primer: `System.Text.Json` writes minus zero as `-0`, and the game's display names hold no-break spaces.

## Design

- **The Catalog owns size and shape** (ADR-0039). World never sees a class-name pattern, a roof flag or a clearance box. Without `FoundationShapes`, those would spread over the translator.
- **`FoundationsDocument` owns what is stored and which pieces count as foundations;** `FoundationsResponse` owns the form of the answer. #546 works out its slabs from the document, so from unrounded places.
- **`ICatalogQueries` is wider by one question.** It answers with `CatalogFoundations`, not a list: an empty list couldn't tell "none of these is a foundation" from "I know no foundations".

## Tests

- No committed save holds a wall, pillar or beam in the subsystem. That they are left out is tested on hand-made pieces (`SnapshotFoundationsTests`), and at the HTTP answer with a Catalog that lacks one class.
- Every foundation class in the Docs file fixture is held against its display name. The code itself never reads the display name, which depends on the file's language.
- That only this answer reads the column was checked in the code: every other query of `Snapshots` selects its columns. No test guards it.
- BR-W15 has no test yet: its slabs come in #546, so it stays on the list of untested rules.

## Shortcuts

- **`CatalogFoundationShape` and `CatalogFoundationTop` repeat the domain's enums,** since a module's Contracts can't refer to its domain. They are matched by name. A deeper version would generate one from the other; two short lists aren't worth that now.
- **The stored `Top` has no reader until #546.** It is stored now, so a save imported after this ticket doesn't have to be imported again for its slabs.

## Technical choices to overrule

- **Rounding in the answer:** places to 0.1 cm, rotations to 5 decimals, which moves a corner of an 8 m foundation by less than 0.1 cm. Rotations are listed once each, since most pieces share a few.
- **The rise is the box's height** for everything that slopes, on top or underneath, quarter pipes included. The Docs file's own elevation is half of it for double ramps and 0 for corner ramps.
- **A class with a name nobody knows** in the game's foundation group counts as flat, and in its ramp group as a ramp, by its flags. A class without a box is left out.
- **A save without a single lightweight piece holds an empty list,** also when the Catalog knew no foundations: importing again would change nothing. With walls only and such a Catalog it says `unknownToTheCatalog`, since it can't tell a wall from a foundation then.
- **A foundation that a newer game no longer has** still counts as known, as every Catalog entry does (ADR-0009).
- **The pieces are stored as JSON with a name per number,** not as bare arrays: easier to read back, somewhat larger. The size and time on the owner's world are not measured yet.
