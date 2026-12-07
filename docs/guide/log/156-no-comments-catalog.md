# Step 156 · No comments: the Catalog

Ticket #138 of spec #134 (no comments, ADR-0036). The first module batch: Catalog.Domain, the Catalog module and Catalog.Contracts, with their unit tests, hold no comment any more. Branch `refactor/no-comments-138`.

## What was built

- **One rename reached the contract and the database**, in its own commit before the refactor:
  - `Pump.HeadLiftMetres` → `DesignHeadLiftMetres`, and so `CatalogPump.DesignHeadLiftMetres` in Catalog.Contracts and the column `catalog.pumps.head_lift_metres` → `design_head_lift_metres`. The Catalog reads a pump's `mDesignPressure`, and a comment said so; since #129 the glossary names a **design** and a **max** head lift, so the name says which one.
  - The migration `RenamePumpDesignHeadLift` is a `RenameColumn`: stored pumps keep their head lift. Nothing else is stored under the name: the World's `PumpDocument` (a snapshot's jsonb) keeps its own `HeadLiftMetres`, so no stored analysis changes.
  - **The migration's test** (`Api.IntegrationTests/Catalog/CatalogMigrationTests.cs`): it migrates the shared database back to `AddItemGas`, writes a pump in the old shape with SQL, migrates to the latest and reads the pump back through `ICatalogQueries.GetPumpsAsync`. Red first: it named `DesignHeadLiftMetres` before the contract had it.
  - Two callers outside the batch changed with the contract, one line each: `SnapshotDocument` (World) and `ProbeCatalog` (the pipe probe).
  - The HTTP API doesn't serve pumps, so the web client didn't change.
- **The refactor commit:** 463 comment lines out of 123 files, all of them whole-line `//` and `///` comments; their 123 lines leave `comment-allowlist.txt`.
- **Names where a comment explained one** (all private or local):
  - `ClearanceDataParser`: `Turn` → `TurnByQuaternion`, `Exact` → `AsWritten` (a number as the file writes it, without the trailing zeros a `decimal` keeps), `Centimetres` → `RoundedToHundredthOfACentimetre` (a turn leaves 1e-14 dust).
  - `MapArt.Create`: `full` → `formsFullGrid`.
- **Rule links, as `Rule` traits** (five rules leave `untested-rules.txt`):

  | Rule | Where the comment sat | The tests that carry it now |
  |---|---|---|
  | BR-A7 | `Storage`, `Item.StackSize`, the Docs file's storage sections, `GetStoragesAsync` | `StorageTests` (class), the translator's stack size and inventory tests, and a **new** `CatalogQueriesTests.What_a_building_with_an_inventory_holds_is_found_by_its_class_name_in_slots_or_cubic_metres` |
  | BR-A8 | `Generator`, `TranslateToGenerators`, `GetGeneratorsAsync` | `GeneratorTests` (class), the translator's generator tests, `A_generator_is_found_by_its_class_name_with_its_power_and_fuels` |
  | BR-A16 | `DronePort`, `TranslateToDronePorts`, `GetDronePortsAsync` | `DronePortTests` (class), the translator's drone port tests, `A_drone_port_is_found_by_its_class_name_with_its_trip_cost_and_fuels` |
  | BR-A22 | `Item.IsGas`, `CatalogItem.IsGas` | the translator's gas tests and its pump head lift test |
  | BR-W9 | `Purity`, `CatalogResourceNode.Purity` | `ResourceNodeTableReaderTests.A_purity_is_read` |

- **Tests written for rules:** one, for BR-A7: `GetStoragesAsync` was the one query with a `BR-…` comment and no test.
- **Where the comments' knowledge lives now:** the jsonb value objects in ADR-0007's amendment; the transaction inside the execution strategy in `CODING_STANDARDS.md`; STJ's discriminators, `decimal`'s scale, enum binding, antiforgery and EF's mapping by setter in the primer, as before; the rest in the business rules, the glossary and the tests' names.

Files: `src/Modules/Catalog/**`, `tests/SatisfactoryLedger.Catalog.Tests/**`, `tests/SatisfactoryLedger.Catalog.Domain.Tests/**`, `tests/SatisfactoryLedger.Api.IntegrationTests/Catalog/CatalogMigrationTests.cs` and `CatalogQueriesTests.cs`, `comment-allowlist.txt`, `tests/SatisfactoryLedger.ArchitectureTests/untested-rules.txt`, `docs/guide/primer.md`.

## Technical choices to overrule

- **One rename on the contract and in the database, no more.** Other names a comment explained are on the contract or the HTTP API and read by other batches' files: `MapArt.X0`/`Y0` (the west and north edges, read by the map page), `Generator.PowerMegawatts` (at 100% clock speed), `Extractor.AmountPerCycle` (on a normal node at 100%). Their meaning is in the glossary and the business rules (BR-W9's extraction rate, BR-A8's power production), so the names stay.
- **The API integration tests' `Catalog` folder stays with #142**, which names the API integration tests as its batch; this batch only added to `CatalogQueriesTests` (two traits and the BR-A7 test) and wrote `CatalogMigrationTests`.
- **The migration test runs on the shared database**, going back one migration and forward again, rather than on a database of its own: the integration tests run one at a time (`parallelizeTestCollections: false`), and the `finally` migrates forward even when the test fails.
- **Traits on whole classes** where the class is about one rule (`StorageTests`, `GeneratorTests`, `DronePortTests`); on single tests elsewhere.
- **BR-W9 is carried by reading a purity**, the Catalog's part of the rule (purity comes from the game's map); the multiplier lives in the World module, whose batches may carry it too.
- **The comments went by script** (whole-line `//` and `///` only; the batch had no trailing or block comments), then the renames and traits by hand.

## Design

- **The module that owns the concept:** the Catalog owns "a pump's head lift". Its interface (`ICatalogQueries`) keeps its shape; one record member is renamed.
- **Deletion test:** `CatalogMigrationTests` passes: without it, a rename done as a drop and an add would lose every stored pump unseen. The private renames add no type.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`dotnet dnx dotnet-ef … migrations add`** runs the EF tool at a given version without installing it (primer: `dotnet dnx dotnet-ef`). A renamed property comes out as `RenameColumn`. | `npx` for Node; in Java the Flyway or Liquibase plugin sits in the `pom.xml`, and a rename is a script you write. |
| **`IMigrator.MigrateAsync("<migration>")`** takes the database to that migration, running the `Down` of the ones after it (primer: A migration test). | Flyway's `target`, or Liquibase's `rollback`; Flyway Community has no undo, so you'd recreate the database. |
| **`[Trait]` on a class** applies to all its tests, as JUnit 5's `@Tag` on a class does. | `@Tag("BR-A7")` on the test class. |
