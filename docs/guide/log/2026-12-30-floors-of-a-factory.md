# The floors of a factory in the answer (#554)

**Kind:** feature

The factories answer gives each factory its floors by BR-W16: number, height, slabs and buildings, from the bottom up, with the roof apart. No page shows them yet; #555 and later do.

## What was built

- **BR-W15 corrected first** (own commit), by the owner's two answers of 2026-12-30: only a slab that belongs to a factory decides for the slab it lies on, so a loose foundation no longer takes a roof from its factory; and of several, the one over most of the foundations decides, at a tie the lowest.
- **`Slabs.FloorsOf(factory)`** in the World domain owns the whole rule. A `FactoryInPlace` is its machines, its own logistics, and the places its own lines run through. The answer is a `FloorsOfAFactory`: `Floor`s and a `Roof` or none.
- **Behind it:** `SlabsInAFactory` finds the slabs in play and puts slabs and buildings on floors; `SlabInAFactory` has the 4 m and the 75%, `SlabsInAFactory` the 15 m, each in one place. `FactoryFootprint` is the outline around the machines, counted in squares of 2 x 2 m.
- **The answer:** `floors` and `roof` on each factory. `FactoriesOnSlabs` replaces `SlabsOfFactories`: it works the slabs out once per request, for the owners and for all floors. Only the factories endpoint does this. Nothing is stored (ADR-0039), so an edit shows at the next request.
- **The curve of a belt** is sampled in `CurvePointDocument.Along`; `ExistingWays` had it to itself.
- **`scripts/agent/owner-times.sh`** times the factories answer too, with the owner's factories defined from a file.

**Tests.** `FloorsTests` has a test per sentence of BR-W16, seen failing against an empty answer first, and one that shuffles what goes in. `FactoryTracesTests` has one for own and shared lines, also red first. The API tests came after the code: five refineries under the decks of the Pipe Test World have three floors, none after an edit to one refinery, and three again after an edit back. BR-W16 is off the list of untested rules, which is now empty.

**Answers made by hand:** `web/e2e/fixtures/api.json` got `"floors": []` and `"roof": null` for Iron Plates. Recording anew would have needed the AppHost.

## The owner's answers, afterwards

Two questions of this log were answered on 2026-12-30 and built on `feat/554-floors-owner-answers`, a commit each:

1. **Only the factory's own lines are "on" a slab.** A deck with only shared lines on it is empty: the roof at the top, elsewhere part of the next floor. On the owner's save this did what was foretold: 33 factories have their top floor as the roof now, so 46 have a roof instead of 13, and Alclad Aluminium Sheets lost its floor at 182 m. Nothing else in the list changed. The walk over everything connected is gone from the factories answer.
2. **A subfloor goes with the floor under it in its own tower,** and the buildings on a slab follow the slab. On the owner's save this moved no slab and no building.

## Time and size

On a copy of the owner's save (93,005 foundations, 8,930 slabs) with their 72 factories, read from the running app with GET requests and defined on the copy. Median of 15, query included, in Release:

| Factories answer | `origin/main` | with the floors | extra |
|---|---|---|---|
| Before the answers, first pair | 1.53 s | 2.47 s | 0.95 s |
| Before the answers, second pair | 1.51 s | 2.50 s | 0.99 s |
| After the answers, first pair | 1.91 s | 2.49 s | 0.58 s |
| After the answers, second pair | 1.81 s | 2.60 s | 0.79 s |
| First request after a start | 1.7 to 2.0 s | 3.5 to 3.8 s | 1.5 to 2 s |
| Size as sent | 0.05 MB | 0.16 MB | 0.11 MB |
| Size unpacked | 1.51 MB | 3.56 MB | 2.05 MB |

**The limit is 1 s for #553 and #554 together.** Before the answers it was just inside. The later pairs ran while other work kept the computer busy, `main` too was 0.3 s slower, so their smaller difference isn't proof of a gain that size. Timed apart, leaving out the shared lines saves about 0.1 s. The branch also has the ids of #552 in the answer.

Where it goes, timed apart in a test of its own: 0.13 s to read the foundations from JSON, 0.28 s for the slabs, 0.20 s for their owners and 0.13 s for the floors. What each factory is connected to took another 0.09 s, until the owner's answer. The remaining 0.1 to 0.2 s is the query and the bigger answer.

What made it faster, all in the domain and with the same answer on the owner's save: no LINQ over the four corners of each piece, the sides of a shape worked out once, a cheap check that two pieces are close enough to touch, and owners looked at before ground is compared.

## Floors per factory

For the owner to judge. Heights in metres. **The prototype's counts per factory were recorded nowhere,** so there is nothing to put beside them. What is known of it: at 60% Stators, Rotors, Cable and AI Limiters went wrong, and from 75 to 80% they were right; at 85% Aluminium Ingots lost a floor; 3 m instead of 4 changed nothing. 63 factories have floors, 9 have none, 46 have a roof. This is the list after the owner's answers. It was made again on `feat/551-review-fixes`, once a lift counts only where it ends and a deck lying on another is counted per foundation: no factory's floors, roof or slabs changed.

| Factory | Floors | Heights | Roof |
|---|---|---|---|
| AI Expansion Servers | 3 | 88.8, 105.8, 122.8 | - |
| AI Limiters | 2 | 88.8, 106.8 | 124.8 |
| Adaptive Control Units | 2 | 88.8, 105.8 | 122.8 |
| Alclad Aluminium Sheets | 3 | 195, 208, 221 | - |
| Alien Power Matrix | 3 | 88.8, 105.8, 122.8 | - |
| Aluminium Ingots | 2 | 182, 194 | - |
| Alumnium Casings | 7 | 182, 195, 208, 221, 234, 247, 260 | 273 |
| Assembly Director Systems | 2 | 88.8, 101.8 | 114.8 |
| Automated Wiring | 2 | 88.8, 101.8 | 114.8 |
| Ballistic Warp Drives | 3 | 88.8, 105.8, 122.8 | - |
| Biochemical Sculptors | 3 | 88.8, 105.8, 122.8 | - |
| Cable | 4 | 88.8, 106.8, 124.8, 142.8 | 160.8 |
| Circuit Boards | 4 | 88.8, 101.8, 114.8, 127.8 | 140.8 |
| Compacted Coal Power Plant | none | - | - |
| Computers | 2 | 88.8, 101.8 | 114.8 |
| Concrete | 5 | 29.7, 37.7, 73.7, 81.7, 117.7 | - |
| Cooling Systems | 5 | 64.8, 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Copper Ingots For Aluminium | 8 | 52, 60, 96, 104, 140, 148, 184, 192 | 228 |
| Copper Powder Tower 1 | 11 | 17, 25, 61, 69, 105, 113, 149, 157, 193, 201, 237 | - |
| Copper Powder Tower 2 | 12 | 52, 60, 96, 104, 140, 148, 184, 192, 228, 236, 272, 280 | 316 |
| Copper Powder Tower 3 | 11 | 34, 42, 78, 86, 122, 130, 166, 174, 210, 218, 254 | - |
| Copper Sheets | 3 | 88.8, 105.8, 122.8 | - |
| Crystal Oscillators | 4 | 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Dark Matter Crystals | 3 | 88.8, 121.8, 154.8 | 187.8 |
| Dark Matter Residue | none | - | - |
| Electromagnetic Control Rods | 2 | 88.8, 101.8 | 114.8 |
| Encased Industrial Beams | 4 | 88.8, 101.8, 114.8, 127.8 | 140.8 |
| Ficsite Trigons | 22 | 29.7, 37.7, 49.7, 71.7, 81.7, 92.7, 113.7, 117.7, 125.7, 134.7, 155.7, 161.7, 169.7, 176.7, 205.7, 213.7, 249.7, 257.7, 293.7, 301.7, 337.7, 345.7 | 381.7 |
| Fisconium Fuel Rods | 2 | 82, 111 | 130 |
| Fisconium Power Plant | none | - | - |
| Fused Modular Frames | 3 | 64.8, 88.8, 105.8 | 122.8 |
| Heat Sinks | 2 | 88.8, 101.8 | 114.8 |
| Heavy Modular Frames | 6 | 88.8, 109.8, 130.8, 151.8, 172.8, 193.8 | 214.8 |
| Iron Plates and Rods | 3 | 88.8, 105.8, 122.8 | - |
| Magnetic Field Generators | 2 | 88.8, 101.8 | 114.8 |
| Modular Engines | 2 | 88.8, 105.8 | 122.8 |
| Modular Frames | 10 | 88.8, 105.8, 122.8, 139.8, 156.8, 173.8, 190.8, 207.8, 224.8, 241.8 | 258.8 |
| Motors | 2 | 88.8, 101.8 | 114.8 |
| Neural Quantum Processors | 2 | 88.8, 105.8 | 122.8 |
| Nuclear Pasta | 2 | 88.8, 121.8 | 154.8 |
| Packaged Rocket Fuel | none | - | - |
| Plastic | none | - | - |
| Plutonium Fuel Rods | none | - | - |
| Plutoniun Power Plants | none | - | - |
| Power Shards | 2 | 88.8, 105.8 | 122.8 |
| Pressure Conversion Cubes | 2 | 88.8, 101.8 | 114.8 |
| Pure Copper Ingots Tower | 20 | 144, 152, 188, 196, 232, 240, 276, 284, 320, 328, 364, 372, 408, 416, 452, 460, 496, 504, 540, 548 | 584 |
| Quartz Crystals | 4 | 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Quickwire | 3 | 88.8, 105.8, 122.8 | - |
| Radio Control Systems | 4 | 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Reanimated SAM | 6 | 76, 86, 96, 106, 116, 126 | 136 |
| Reinforced Iron Plates | 4 | 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Rocket Fuel | 3 | -77, -64, -31 | - |
| Rocket Fuel Power Plant | 16 | -64, -35, -6, 23, 52, 81, 110, 139, 168, 197, 226, 255, 284, 313, 342, 371 | - |
| Rotors | 4 | 88.8, 106.8, 124.8, 142.8 | 160.8 |
| Rubber | none | - | - |
| SAM Fluctuators | 2 | 88.8, 106.8 | 124.8 |
| Silica | 3 | 88.8, 105.8, 122.8 | - |
| Singularity Cells | 2 | 88.8, 122.8 | 156.8 |
| Smart Plating | 2 | 88.8, 101.8 | 114.8 |
| Stators | 4 | 88.8, 112.8, 136.8, 160.8 | 184.8 |
| Steel Beams | 4 | 88.8, 106.8, 124.8, 142.8 | 160.8 |
| Steel Pipes | 3 | 88.8, 106.8, 124.8 | - |
| Supercomputers | 2 | 88.8, 101.8 | 114.8 |
| Superposition Oscillators | 4 | 88.8, 105.8, 122.8, 139.8 | 156.8 |
| Thermal Propulsion Rockets | 2 | 88.8, 105.8 | 122.8 |
| Time Crystals | 5 | -7.1, 13.9, 25.9, 34.9, 58.9 | 91.9 |
| Turbo Motors | 2 | 88.8, 105.8 | 122.8 |
| Uranium Fuel Units | 2 | 82, 95 | 112 |
| Uranium Power Plant | none | - | - |
| Versatile Frameworks | 2 | 88.8, 101.8 | 114.8 |
| Wire | 3 | 88.8, 105.8, 122.8 | - |

## .NET points worth noticing

- **`Lazy<T>` inside a domain object:** `Slab` works out whether it is wider than one foundation on the first read, and `Slabs` builds its grid so. In Java: Guava's `Suppliers.memoize` (primer, *Backend*).
- **`??=`** fills a field on its first use: `acrossItsSides ??= DirectionsAcrossItsSides()`. It is the short form of Java's `if (x == null) x = ...`, and like that not safe between threads; one request uses one `Slabs`.
- **`ulong` words as a set:** `GroundInside` keeps one bit per square, like Java's `BitSet`. `BitOperations.PopCount` is `Long.bitCount`. .NET's own `BitArray` can't count its bits.
- **LINQ costs in a hot loop:** `Min`, `Max` and `Average` over four corners, 90,000 times, each go through an enumerator object. Plain loops there, and skipping pairs too far apart to touch, took the slab function from 0.46 to 0.28 s in a test of its own.

## Design

- **Owner of the concept:** `Slabs`. Its interface grew by one method that hides the outline, the squares, subfloors and the roof.
- **`Slabs` is a class now, not a record:** it holds the grid both questions share, and can only be made by `Slabs.Of`.
- **Deletion test:** without `FactoriesOnSlabs`, `FactoryTraces` would have to know footprints, curves and foundations.

## Shortcuts

- **Coverage is counted in squares of 2 x 2 m,** as in the prototype, so a share close to 75% can fall either way. The deep version works out the area of the shapes themselves.
- **The slabs are still worked out on each request,** and now cost more of it. The deep version stores them with the snapshot.
- **A foundation counts as the outline of its flat top,** as in #553.

## For the owner to decide

- **"Nothing on it" means nothing of this factory,** so an empty slab with another factory's machines on it still goes with the next floor or the roof. The first answer says so for shared lines, and BR-W16 now reads "nothing of the factory on it".
- **No limit upwards.** The prototype looked no further than 15 m above the highest building; the rule only names 15 m below. In the owner's factories no slab lies further up than about 33 m above the feet of the highest machine.

## Technical choices to overrule

- **"The floor under it"** is the highest floor, no higher than the subfloor, that has a slab at its own height or above under a part of the subfloor. A subfloor on another one goes with the floor under both. With no floor under it, a subfloor goes by its height.
- **A slab one foundation wide** still goes by its height, also in another tower. Going with the floor under it would put a column beside a tower on floor 1 from bottom to top; Pure Copper Ingots Tower has one of 75 slabs.
- **A building over two slabs at the same height** follows the one with most foundations under it, at a tie the lowest. A splitter follows the highest slab at most 3 m under it.
- **Exactly 4 m** counts, within the slabs' own 5 cm. The same 5 cm holds for the 15 m.
- **The 15 m** is measured from the feet of the lowest machine. The 15 m margin of the 3D view in the web is another concept.
- **A line is on the highest slab under it, at most 3 m up.**
- **Wider than one foundation** means more than 8 m in the direction of every foundation in the slab, over the whole slab.
- **The height of a floor** is its lowest starting slab, and of the roof its lowest slab.
- **Buildings** of a floor are the factory's machines and own logistics with a place. Belts, lifts and pipes aren't named, since the web cuts them; shared splitters aren't either.
