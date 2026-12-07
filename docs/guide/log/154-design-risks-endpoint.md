# Step 154 · The design risks endpoint, with a pump without power

The tracer bullet of the spec *Pipe design risks: the first twelve checks* (#133), ticket #150. Branch `feat/design-risks-endpoint`.

## What was built

`GET /api/v1/world/snapshots/{id}/design-risks`: the design risks of a snapshot's pipe networks, with one check so far, **a pump without power**. The response has two lists:

- **risks**: each design risk with its **kind**, the **piece** (its id, and its **position** in metres: a pipe by its middle), the **machines** at the ends of its network's pipes (id, class, recipe), and whether its network is **unconnected**.
- **kinds**: per kind a **title**, a **summary** of the Pipeline Manual's advice and its **pages**, no rule number (the owner, 2026-12-07: the numbers were ours, not the manual's), how many hit, and whether it was **checked**. A snapshot from before version 16 doesn't say whether a pump has power, so that check is left out and says so.

On the pipe test world, "6 Wrong" hits and "6 Right" doesn't.

## How

- **Domain (`World.Domain/Pipes`):** `PipeLayout` holds a world's pipe networks as the design risks read them: the pieces (`PipePart`, with its kind and a pump's power), the networks as the snapshot derives them (BR-A6), the buildings at the pipes' ends (`PipeEnd`, a station or not), and whether the snapshot knows pump power. `DesignRisks.Find(layout)` returns a `DesignRiskReport`: the risks and the kinds it couldn't check. It walks one network at a time, so each risk knows its network's machines and whether it's unconnected.
- **World module (`DesignRisks/`):** `SnapshotDesignRisks.For(snapshot)` turns a stored snapshot into the layout and the report into the response, with the texts from `DesignRiskTexts`. `DesignRiskEndpoints` serves it, beside the map's endpoint. Like the map, it's computed when asked for: no solver, no analysis service.
- **Tests:** `DesignRisksTests` in World.Tests reads the pipe test world (`PipeTestWorld`, linked from the save reader's fixtures) and finds a build's network by its sign, from the save's signs: the snapshot never carries them. `WorldDesignRiskApiTests` imports the test world through the API with the real Docs file.

## Technical choices to overrule

- **The hub left out of a network's machines:** each pipe network has a hub buildable (ADR-0023) connected to its pipes. It's the model's, not a building, so it isn't a pipe end.
- **Numbers empty for now:** each risk has its named numbers (the height left near the limit, rates) in the contract; a pump without power gets its first one, the pipes only it lifts, in #152.
- **Machines by class and recipe, not by name:** like the map's endpoint; the web app turns a class into its name from the Catalog (`CatalogNames`). The spec says "by id and name".
- **Piece kinds the checks don't read yet** (junction, valve, buffer): #133's tickets use them next.
- **Position in metres**, as the spec asks, while the map's endpoint gives centimetres. A design risk is read by a player; the map's positions feed its drawing.

## Review

- **Standards:** the layout walked the networks itself, a second copy of `SnapshotDocument.PipeNetworks()` (BR-A6), and the tests used the first: the layout now takes the snapshot's networks. The rule wasn't in `business-rules.md`: it's BR-A24 now. A test asserted two behaviours (the machines and *connected*): two tests now.
- **Spec:** "left out before version 16" went by whether a pump's power was missing, so a snapshot from before 16 without pumps said *checked*: it goes by the snapshot's version now, and the test sets the version. The contract's numbers were missing: they're there, empty until #152. Not covered yet: a risk marked *unconnected* ("FFP Idle" with #155), and the head lift sharing the layout (#151).

## Design

- **The module that owns the concept:** the World module; the checks in its domain (`World.Domain/Pipes`), beside `HeadLift`. A new interface: `DesignRisks.Find(PipeLayout)`, one deep entry point for every check to come, not one function per rule.
- **Deletion test:** delete `PipeLayout` and each check would walk the snapshot's buildables, connections and links itself, as the probe did; it earns its place. `PipeEnd.IsStation` is the one fact the domain needs about a building to tell an unconnected network. `DesignRiskTexts` holds what the player reads, apart from the domain, so the wording can change without touching a check. The head lift estimate (`PipeHeadLifts`) doesn't use the layout yet; #151 changes it and can move it over.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **A `using` alias for a name clash:** inside `namespace SatisfactoryLedger.World.DesignRisks`, `DesignRisks` is the namespace, so the domain's class needs another name: `using PipeDesignRisks = …Pipes.DesignRisks;`. | Java resolves a simple name to the class first and has no aliases; a clash is solved with the fully qualified name. |
| **`unchecked` is a keyword** (integer overflow), so it can't name a variable; the code says `leftOut`. | Java has no such keyword. |
| **`Enum.GetValues<DesignRiskKind>()`** lists every kind, so the response has one entry per kind even when it never hits; a new kind without its text throws in `DesignRiskTexts`. | `DesignRiskKind.values()`. |
| **An enum in the JSON as camelCase text** (`"pumpWithoutPower"`), as the API's serializer is set up, and as a string enum in the OpenAPI document the web client is generated from. | Jackson writes an enum's name (`PUMP_WITHOUT_POWER`) unless told otherwise. |
