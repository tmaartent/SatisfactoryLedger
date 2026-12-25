# Pipe risks before the map is in

The owner saw raw ids instead of building names in the *Pipe design* tab on a phone (`Persistent_Level:PersistentLevel.Build_IndustrialTank_C_2146813668`), and a click on such a row didn't move the map.

Both had one cause. The names and the places came from the map's answer, which is 23.5 MB for the owner's world and was sent uncompressed. The design risks come in long before it.

## What was built

- **The name** comes from the class in the id while the map is loading (`designRiskNames` in `design-risk-list.ts`).
- **The focus** uses the risk's own position while the map is loading (`linkedPoint` in `map-page.ts`, `placeOf` in `pipe-risks-on-the-map.ts`). The yellow ring is there at once; the tooltip follows with the map.
- **The view stays put** when the map comes in, so it no longer jumps back after the reader has moved it: the first place found for a piece holds until another piece or snapshot is chosen.
- **The API compresses its answers** (`Program.cs`).

Measured on the owner's world as a phone at 10 Mbit/s:

| | Before | After |
|---|---|---|
| The map's answer | 23.5 MB | 1.6 MB |
| The map is in | 35 s | 9 s |

## .NET points worth noticing

- **Response compression is opt-in**, and over HTTPS a second time (`EnableForHttps`). Spring Boot has the one setting `server.compression.enabled`. See the primer, *Backend*.
- **The default Brotli level is the fastest one**, and it made this answer larger (4.0 MB) than gzip did (2.8 MB). `CompressionLevel.Optimal` gives 1.6 MB.

## Design

- **`pipeRisksOnTheMap`** gains `placeOf(piece)`, which hides that a risk's position is in metres. The map page still owns the focus, so nothing else moves the view for it.
- **`designRiskNames`** keeps its interface.

## Shortcuts

- **The class is read from the id's text.** The deep version has the API send the class name with each risk, as it does for the machines. That needs a new version of the stored pipe results, so every snapshot is worked out again.
- **Only the pipe risks know their place before the map is in.** A link from another list, such as *Unused supply*, still waits for the map.

## Technical choices to overrule

- **Compression over HTTPS.** It can leak a secret that stands next to text an attacker chooses (BREACH). This API has no login and no secrets; look at it again if it gets them.
- **A pipe's ring can stand a little off its middle** when it was chosen before the map was in: the risk stands on the middle point of its curve, the map takes the middle between its two ends. The review of the PR found that the view moved to the second one.

## Tests

- `e2e/pipe-design.spec.ts`: the name and the focus with the map held back, and no move when it comes in, for a pump and for a pipe with two middles. It failed on the raw id before the fix.
- Without a test: a ring left behind when the next piece chosen has no place until the map is in (`markLinkedBuildable`).
- `e2e/pipe-design-3d.spec.ts` looked for a part by its raw id; it now looks for *Water Extractor*.
- `pipe-risk-choice.spec.ts`, `pipe-risks-on-the-map.spec.ts`, `WorldMapApiTests`: the name from the id, the place of a piece, the compressed map.
