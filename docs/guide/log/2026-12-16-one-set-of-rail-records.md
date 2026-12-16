# 2026-12-16 · One set of rail records

Ticket #344 of the spec *Deepening the rail modules* (#343), card 8 of the architecture review. Branch `feat/344-one-set-of-rail-records`, from `feat/343-deepening-rail-modules`.

## What changed, and why

- **The snapshot keeps the Contracts rail layout itself.** `SnapshotDocument.Rails` is a `Contracts.Rails.RailLayoutDocument?`. The snapshot's own rails, track, signal, track join, track end, train station, platform, buffer stop, train and vehicle documents are deleted (ten files). They were twins of the Contracts records, copied field by field on every request for the rails document.
- **The save-to-layout step is a small static**, `Snapshots/SavedRailLayout.From(SavedRails)`. It is the old `RailsDocument.From` with the Contracts records and the same rounding (curve points to 2 decimals, signal positions in centimetres).
- **The rails document wraps the layout:** `SnapshotToRailsDocument` is now `new RailsDocument(CurrentVersion, snapshot.Rails)`. No field-by-field copier remains.
- **The stored JSON is unchanged,** so the snapshot version stays 17 and `RailsResult.CurrentVersion` and `RailsDocument.CurrentVersion` stay. The Domain rail enums stay (the save step maps them to the Contracts enums by name, with `As<>()`).
- **A test** (`SnapshotDocumentTests`): the rail test world's stored version 17 JSON is read and written back; its `rails` node is identical.
- The note that the records are split again only when they differ is one line in `docs/architecture/overview.md`, not in code (ADR-0036 bans comments).

## .NET points

- **A record is its own DTO.** In Spring you often keep an entity and a Jackson DTO and map between them (MapStruct). Here System.Text.Json serializes the Contracts record directly, so one record serves as the stored shape and the wire shape. The price is that a change to one is a change to both, which is what the overview line says.

## Technical choices to overrule

- **The static is named `SavedRailLayout` and lives in World/Snapshots,** beside the `SnapshotDocument` that calls it. Alternative: put it in World/Rails with the other converter.
- **`SnapshotToRailsDocument` stays** as a one-line extension (`Wire.RailsDocument.From(snapshot)`) so its four callers don't change.
- **The round-trip test compares `JsonNode`s** of the rails (`JsonNode.DeepEquals`) rather than strings, so property order can't fail it.

## Checks

`check.sh dotnet` green.
