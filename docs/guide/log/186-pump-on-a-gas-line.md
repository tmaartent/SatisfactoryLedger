# Step 186 · A pump on a gas line

Ticket #237 of spec #235 (needless parts), on branch `feat/237-pump-on-a-gas-line` off `feat/needless-parts`. The second **needless part** kind, in the shape step 185 built.

## What was built

- **World domain:** `NeedlessPartKind.PumpOnAGasLine`, needing `KnownPipeFacts.Gases` (so it is not checked, with the design risks' reason, when the snapshot doesn't say which fluids are gases). `NeedlessPartsOf` reports every pump with `CarriesGas: true`, whatever its height or power, with no numbers. *A pump without power* now skips a pump on a gas line (BR-A24: "not on a gas line"); *a pump that lifts nothing* already skipped gas lines, so a pump is never reported twice.
- **Adapter:** the kind's text in `DesignRiskTexts` (title *A pump on a gas line*, p. 5, "Gas has no head lift, so a pump on it does nothing but draw power."). Nothing else: the response lists every enum member, so the kind appears in `needlessKinds` by itself. `api/openapi.json` regenerated.
- **Web:** one entry in `pipeDesignLooks` (`#b0bec5`, offset `[-5, 20]`). The map tab's section, chips, markers and popups already follow the data.
- **Docs:** BR-A24 says "not on a gas line"; BR-A25 lists the kind.

## Tests

- Hand-made layouts (`PumpOnAGasLineTests`): a powered and an unpowered pump on a gas line reported, the unpowered one no *pump without power*; a pump on a liquid line not this kind (and an unpowered one still *a pump without power*); never also *lifts nothing*; no gas facts, not checked. `HandMadeLayout.Pump` gains `gas`.
- Pipe Test World (`NeedlessPartsTests`): no hit, the kind's texts; with `6 Wrong`'s network made a gas, the pump is reported and not *without power*; `Gases = null` leaves it not checked.
- API test: the kind is in `needlessKinds` with count 0. Journey (`pipe-design.spec.ts`): the section now has two rows, the new one `· 0`; the recorded answers gained the kind (spliced in the way step 185 did; nothing else changed). No new screenshot: the `needless-parts` shot shows one more quiet row.

## The owner's world

Counted after the spec's last merge (review fixes included), with the same throwaway import of *Desert Start Cleaned_autosave_2.sav* into the test database: **3 pumps on a gas line** and **99 pumps that lift nothing**, none on an unconnected network. *A pump without power* stays at **4**, as before this step, so none of the owner's unpowered pumps was on a gas line. The 99 is down from step 185's 119: the review fix reports only the later of two pumps that cover for each other.

## Technical choices to overrule

- **Colour `#b0bec5`, offset `[-5, 20]`:** a lighter blue-grey beside the first needless kind, next to its marker.
- **No numbers** on the kind (nothing to measure); the popup shows the piece and machines only.
- **A gas network's pump counts as soon as `CarriesGas` is set** on it, by the same rule as buffers on a gas line (`PipeHeadLifts.CarryingGas`).

## Design

Same module, `DesignRisks`; its interface is unchanged (one more enum member). Deletion test: deleting the gas branch of `NeedlessPartsOf` brings back *a pump without power* on gas lines only through its own guard, so the two stay one concept, "what a pump does on gas".

**Files:** `World.Domain/Pipes/{DesignRisks,NeedlessPartKind}.cs`; `World/DesignRisks/DesignRiskTexts.cs`; `api/openapi.json`; `World.Domain.Tests/Pipes/{HandMadeLayout,PumpOnAGasLineTests}.cs`; `World.Tests/NeedlessPartsTests.cs`; `Api.IntegrationTests/World/WorldDesignRiskApiTests.cs`; `web/src/app/world/design-risks/design-risk-list.ts`; `web/e2e/{pipe-design.spec.ts,fixtures/api.json}`; `docs/domain/business-rules.md`; `docs/guide/primer.md`; this log.
