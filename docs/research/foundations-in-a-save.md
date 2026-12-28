# What a save holds of foundations

Research for [#532](https://github.com/tmaartent/SatisfactoryLedger/issues/532), part of the map in [#531](https://github.com/tmaartent/SatisfactoryLedger/issues/531). Measured on 2026-12-28.

**In short:** yes, we can read them. Every placed foundation and ramp is in the lightweight buildable subsystem, and our pinned library reads it correctly. Size and thickness come from the clearance box in the Docs file, and the saved position is the middle of that box. Neighbours line up to a tenth of a millimetre or better almost everywhere; one of the three big worlds has a few slabs that are 0.8 and 4.3 cm out.

Each claim is marked **measured** (from saves), **source** (from the game's own files or the library's code) or **inferred**.

## What was measured

| Name here | What | Game build |
|---|---|---|
| World A | The owner's largest world. `big.sav` is an earlier save of it: 136,213 of its 136,218 distinct pieces are the same | 523335 |
| World B | The owner's second desert world | 502094 |
| World C | The owner's older world, save version 52 instead of 60 | 433351 |
| Small world | An early copy of the owner's development world, 38 foundations | 517554 |
| Fixtures | The five saves in `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures` | various |

The game's files are the installed `CommunityResources/Docs/en-US.json` ("the Docs file") and the C++ headers in `CommunityResources/Headers.zip` ("the headers"), under `Source/FactoryGame/Public`.

## 1. Where they are, and whether we read them correctly

**In the lightweight subsystem, with one exception.** In every save, all placed foundations and ramps are in `FGLightweightBuildableSubsystem` and none are actors, except pieces inside a **Blueprint Designer**. *Measured:* world B has 120 glass foundations as actors, and all 120 have the property `mBlueprintDesigner`. *Source:* `ShouldConvertToLightweight()` in `Buildables/FGBuildable.h` requires `mBlueprintDesigner == nullptr`. So reading only the lightweight pieces leaves out exactly the ones that aren't really built.

**The library reads them correctly** (pin [`6904cbe`](https://github.com/tmaartent/SatisfactorySaveNet/blob/6904cbeca7991929b3ca6a06e1289bad5914873f/SatisfactorySaveNet/ExtraDataSerializer.cs#L92-L204)). *Measured* in these ways:

- **An independent reader:** `crosscheck.py` decompresses the save and reads the block without the library. On all ten saves it gives the same classes, counts, positions, rotations and scales as the library, bit for bit.
- **The size fits:** in every save the block ends exactly where the size stored in front of it says.
- **Sane values:** neighbours sit a whole foundation apart (section 5), and machines stand on the tops (section 3).

The independent check matters because the library hides a misread: [`ObjectSerializer`](https://github.com/tmaartent/SatisfactorySaveNet/blob/6904cbeca7991929b3ca6a06e1289bad5914873f/SatisfactorySaveNet/ObjectSerializer.cs#L80-L93) jumps to the object's stored end when it read too little or too much, and at most logs a warning. A future format change could give wrong foundations without an error.

**Things to know when reading:**

- **Skip a piece without a recipe.** It is a removed piece whose slot stays in the save. *Source:* `FRuntimeBuildableInstanceData::Clear()` sets `BuiltWithRecipe` to null, and `IsValidOnLoad()` tests it (`FGLightweightBuildableSubsystem.h`). *Measured:* 46 in world C, 1 in `PipeTestWorld`, 0 elsewhere.
- **Pieces have no id.** The library makes up a random `PathName` at each read, so it can't identify a piece between two imports.
- **Rotation is a full quaternion,** and it's needed: world A has tilted pieces (section 2). Scale is 1 everywhere.
- **Positions** are doubles here, but floats for actors such as machines.
- **Our adapter** ignores the subsystem today: `SaveFileReader` only looks at actors whose class starts with `Build_`. The library already parses the block on every import.

## 2. How many there are, and at how many heights

*Measured.* Pieces of the Docs file's foundation and ramp groups, without removed slots and Blueprint Designer pieces. "Flat" is foundations, half foundations, frames and glass.

| | World A | World B | World C |
|---|---:|---:|---:|
| **All pieces** | **96,606** | **39,013** | **72,121** |
| Flat | 80,054 | 38,663 | 68,694 |
| Ramps | 1,054 | 110 | 1,061 |
| Double ramps | 291 | 0 | 0 |
| Inverted ramps | 2,847 | 223 | 379 |
| Corner ramps (inverted too) | 78 | 0 | 15 |
| Foundation stairs | 15 | 5 | 117 |
| Inner and outer corner extensions | 8,469 | 8 | 0 |
| Quarter pipes | 197 | 4 | 334 |
| Roofs in the ramp group | 3,601 | 0 | 1,521 |
| Other lightweight pieces (walls, pillars, beams, ...) | 40,001 | 13,133 | 56,300 |
| Distinct tops of level flats, to 1 cm / 1 m | 3,003 / 481 | 611 / 272 | 505 / 420 |
| Tops that hold 90% of the flats | 735 | 139 | 193 |
| Level pieces not at a right angle to the world | 26,971 (29%) | 1,860 (5%) | 2,915 (4%) |
| Tilted pieces | 3,073 | 0 | 0 |

- **Most common classes:** A: `Foundation_Concrete_8x4` 33,840, `FoundationGlass_01` 11,087, `QuarterPipeMiddleOutCorner_Concrete_4x4` 8,417. B: `Foundation_Concrete_8x4` 20,659, `Foundation_Concrete_8x1` 8,941, `FoundationGlass_01` 5,305. C: `Foundation_Concrete_8x4` 27,829, `Foundation_Concrete_8x1` 26,520, `FoundationGlass_01` 8,867. `analyse.py` prints the full lists.
- **Thickness of the flats:** 0.4, 1, 2 and 4 m all occur in each world. In A: 492, 27,728, 4,747 and 47,087.
- **Busiest tops:** A: 88.84 m (6,740), 64.84 m (5,913), 29.67 m (4,461). B: -68 m (2,535), 120 m (1,722). C: -15 m (3,643), -5 m (2,563). Heights are often not whole metres, so they can't be rounded to a metre.
- **Tilted in A:** 2,179 flats, 681 inverted ramps, 117 extensions, 95 ramps and 1 corner ramp, mostly by 10°, 4° or 30°. 21 pieces are upside down.
- **Same place twice:** a few level flats share middle and size with another: 14 pairs in A, 33 in B, 36 in C, 36 in `RailTestWorld`.
- **For scale:** world A has 84,793 actors with a `Build_` class, belts, cables and poles included.

### The fixtures

All fixture pieces are level and at right angles to the world. All but 14 are flat.

| Fixture | Pieces | Thickness | Tops | Stacked directly | A flat with room below another | Ramps |
|---|---:|---|---:|---:|---:|---|
| Development | 239 | 4 m | 2 | 4 | 0 | none |
| Generators | 340 | 4 m | 2 | 4 | 0 | none |
| PipeTestWorld | 2,955 | 4 m: 2,731; 1 m: 224 | 19 | 273 | 9 | none |
| RailTestWorld | 8,580 | 4 m | 1 | 0 | 0 | none |
| TruckTestWorld | 3,220 | 4 m: 3,204; 1 m: 2 | 2 | 0 | 2 | 12 of 2 m, 2 of 4 m |

**Missing from the fixtures:** foundations at an angle or tilted, half foundations, frames, glass, inverted ramps, neighbours of unlike thickness with level tops, slabs a few centimetres out, and a real factory with several wide floors. `PipeTestWorld` comes closest to floors, but 9 pieces are not storeys.

## 3. Size, thickness, slope and the saved position

**Use the clearance box** (`mClearanceData`). *Source, the Docs file:* each of the 231 classes in the two groups has exactly one box, centred on the origin. The fields `mWidth`, `mDepth` and `mHeight` agree with it for 212 classes. For the other 19 the box is the better value:

- 15 **double ramps** have half their height in `mHeight` (the "8 m" one says 400).
- 4 **flat roofs** have `mHeight` 0, with a box of 50 cm.

`mDepth` runs along the piece's own X and `mWidth` along its Y: a half foundation is 4 m along X and 8 m along Y. The class name isn't a safe source: `Build_QuarterPipeMiddleInCorner_Grip_8x1_C` and `..._8x2_C` are called 1 m and 2 m, but field and box both say 4 m. Which is right is unknown; no measured save holds one.

**The Catalog already imports these boxes.** `SatisfactoryImporter.FootprintsOf` takes every class with a valid clearance box, and `Footprint.Around` uses the soft boxes when there are no solid ones, as here. Read in the code, not run.

**The saved position is the middle.** *Source:* "Origo is assumed to be half way between" (`mHeight` in `Buildables/FGBuildableFoundation.h`). *Measured,* two ways:

- **Stacks of unlike thickness:** the height difference fits "middle" for 1,575 pairs in A, 113 in B, 648 in C and 32 in `PipeTestWorld`. It fits "top" or "bottom" for 2 pairs in total.
- **Machines** (constructors, smelters, assemblers and five more): their feet are within 0.1 cm of a flat's calculated top for 87% in A (2,012 of 2,301), 90% in B (1,893 of 2,101) and 98% in C (2,897 of 2,971). Measured against the flat's middle, that is 0, 18 and 0 machines. The others weren't looked into; they may stand on the ground or on another kind of piece.

So **top = position + half the box's height**, for a level piece.

**Slope:** `mElevation` holds the rise. A ramp goes down towards its own +X. *Source:* the comment on `mElevation` in the same header. *Measured:* the high edge meets a flat's top on the -X side 922 times and on the +X side 9 times. The Docs file has no field for the exact shape of corner ramps, quarter pipes, extensions and double ramps, only the box around them.

## 4. Which classes count

*Source, the Docs file:* the native class is the reliable start, not the name. `FGBuildableFoundationLightweight` has 153 classes and `FGBuildableRampLightweight` 78.

| Kind | Classes | How to recognise it | Top (from the game's description, unless noted) |
|---|---:|---|---|
| Foundation 1, 2, 4 m | 15 | foundation group, `Build_Foundation_*` | flat |
| Half foundation 1, 2, 4 m | 15 | `Build_QuarterPipeMiddle_*`, despite the name | flat |
| Frame foundation (4 m), frame floor (0.4 m) | 2 | `mIsFrame` | open frame |
| Glass frame foundation (1 m) | 1 | `Build_FoundationGlass_01_C` | flat (inferred: machines and neighbours line up with it as with others) |
| Ramp 1, 2, 4 m, frame ramp | 16 | ramp group, no flag set | slopes |
| Double ramp | 15 | `mIsDoubleRamp` | slopes |
| Inverted ramp, inverted frame ramp | 16 | `mIsInverted` | **flat**, slopes underneath |
| Up and down corner ramp | 30 | foundation group, name only | slopes |
| Inverted up and down corner | 30 | foundation group, name only | **flat**, slopes underneath |
| Foundation stairs | 15 | ramp group, `Build_Stair_*` | steps |
| Inner and outer corner extension | 30 | `Build_QuarterPipeMiddleInCorner_*`, `...OutCorner_*` | probably flat with a rounded corner (inferred from the name) |
| Quarter pipe, six shapes | 30 | name only | curved |
| Roof and flat roof | 16 | ramp group, `mIsRoof` | a roof |

For inverted pieces the description says "Provides a flat floor to build your factory on", and the game disables snapping on their bottom (`mDisableSnapOn`), where ordinary ramps have it disabled on top. In A, inverted ramps meet a flat's top level with their own 1,932 times on their +X side.

**Look alike but aren't foundations:**

- **Roofs** share the ramp group: `mIsRoof` must be tested, or 3,601 roof pieces in A come along as ramps.
- **Floor holes** (`Build_FoundationPassthrough_*`) are attachments with their own native classes and no clearance box. They sit in a foundation.
- **Stairs** `Build_Stairs_Left_01_C` and `Build_Stairs_Right_01_C` are `FGBuildableStair`.
- **Catwalks, walkways and corner roofs** have their own native classes. Fence ramps (`Build_FenceRamp_*`) are in neither group.

## 5. How exactly neighbours line up

*Measured* on level 8 by 8 m flats of the same facing, with the next one a whole piece away. The numbers count pairs.

| Deviation | A: along / tops | B: along / tops | C: along / tops |
|---|---:|---:|---:|
| up to 0.001 cm | 100,294 / 103,105 | 58,329 / 58,324 | 101,731 / 102,885 |
| up to 0.01 cm | 2,677 / 180 | 0 / 1 | 1,168 / 2 |
| up to 0.1 cm | 419 / 45 | 0 / 0 | 0 / 10 |
| 0.1 to 1 cm | 22 / 0 | 0 / 0 | 0 / 0 |
| 1 to 10 cm | 1 / 61 | 0 / 0 | 0 / 0 |
| 10 to 100 cm | 45 / 67 | 0 / 4 | 2 / 4 |

Sideways looks the same as along. In the fixtures every deviation is at most 0.01 cm.

**Exact equality isn't enough, but 0.1 cm is almost always.** Flats that share an edge at the same top form this many groups, all sizes, facings and angles included:

| Tolerance (gap and height) | A | B | C |
|---|---:|---:|---:|
| 0.01 cm | 8,353 | 2,662 | 5,389 |
| 0.1 cm | 8,321 | 2,662 | 5,386 |
| 1 cm | 8,319 | 2,662 | 5,386 |
| 2 cm | 8,319 | 2,662 | 5,386 |
| 5 cm | 8,313 | 2,662 | 5,386 |
| 10 cm | 8,297 | 2,662 | 5,386 |
| 25 cm | 8,294 | 2,662 | 5,383 |

- **B and C** don't depend on the choice: no touching pair is between 0.1 and 5 cm out.
- **A has two larger slabs that do.** One of 3,602 pieces becomes 4,460 when a 0.81 cm height difference (58 pairs) is allowed. One of 6,739 becomes 7,593 when 4.34 cm (128 pairs) is allowed.
- **A tolerance chains:** neighbours within the tolerance can add up. At 1 cm the largest height spread inside a group is 0.81 cm, at 10 cm it is 8.35 cm.
- **Many groups are small:** 4,287 of A's 8,319 are a single piece (B 887 of 2,662, C 2,629 of 5,386). Groups of ten or more: 899, 655 and 1,308.

## What this means for the next tickets

Options for the owner, not decisions. Nothing here contradicts a standing decision in #531, but the data shows cases they don't settle yet:

1. **"The same height" has to say of what.** Neighbours of unlike thickness usually have level tops, not level middles: 137 pairs in A, 603 in B, 782 in C. The options are top, underside, or both.
2. **Foundations are often stacked in layers.** Another flat lies directly on 16,970 flats in A, 5,325 in B and 7,523 in C. With "a floor runs up to the next slab above", each layer would be a floor without room. Options: merge touching layers, or ask for a minimum height. Some of these stacks may be pillars or walls made of foundations.
3. **Real room between floors** is mostly 8 m or more. Flats with another flat above, 4 to 8 m / 8 to 16 m / 16 m and more: A 1,922 / 5,675 / 20,254, B 1,611 / 8,177 / 4,156, C 530 / 25,965 / 2,825. Under 4 m, not stacked: 263, 221 and 161.
4. **Inverted ramps have a flat top,** so they could count as part of a slab rather than as a ramp. So could inverted corners.
5. **Extensions, quarter pipes and stairs** are in the game's foundation and ramp groups. Whether they count matters most in A, with 8,469 extensions.
6. **Tilted flats** (2,179, only in A) have no single height. Options: draw them but leave them out of slabs, or leave them out altogether.
7. **Tolerance:** 0.1 cm absorbs rounding and joins nothing that was built apart. 1 cm and 5 cm each also join one large pair of slabs in A.
8. **Angles:** touching must work for rectangles at any angle. In A, 29% of the level pieces aren't at right angles to the world.
9. **Amount:** up to about 97,000 pieces in a world, in about 8,300 level groups. That suggests merging before sending or drawing; no drawing time was measured.
10. **A test world** is needed for most rules: see *Missing from the fixtures*.

**Found on the way:** world B's Blueprint Designer also holds machines as ordinary actors (20 constructors, 20 smelters, 10 assemblers, with their belts), marked `mBlueprintDesigner`. `SaveFileReader` has no check for that property, so the app very likely shows them as real machines. That is inferred from the code, not tried.

## Not verified

- **The real meshes.** All sizes are clearance boxes and fields; nothing was compared with the game on screen.
- **Shapes** of double ramps, extensions, corner ramps and quarter pipes.
- **Saves of modded games,** or with a lightweight version other than 2 and 4.
- **Why some machines** don't stand on a flat (section 3).
- **Slab ownership by factory:** not calculated.

## Doing it again

The probe is throwaway and stays on the branch `research/foundations-in-a-save`, in `tools/SatisfactoryLedger.SaveFoundations`. Work on a copy of a save.

```
dotnet run -c Release --project tools/SatisfactoryLedger.SaveFoundations -- <save copy> <out.tsv>
python tools/SatisfactoryLedger.SaveFoundations/crosscheck.py <save copy> <out.tsv>
python tools/SatisfactoryLedger.SaveFoundations/analyse.py <Docs/en-US.json> <out.tsv>
```

A large save takes about 10 seconds to read and as long again to analyse.
