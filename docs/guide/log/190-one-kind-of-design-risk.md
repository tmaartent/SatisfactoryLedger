# Step 190 · One kind of design risk

Ticket #243 of spec #242, on branch `feat/243-one-kind-of-design-risk` off `feat/one-kind-of-design-risk`. A prefactor in the domain: a **needless part** is a **design risk** of its own kind (BR-A25), so the finder gives one list. The API's answer is unchanged; #244 changes it and the web.

## What was built

- **One list of kinds:** `DesignRiskKind` takes *a pump that lifts nothing* and *a pump on a gas line*, last, 15 in all. `NeedlessPart` and `NeedlessPartKind` are deleted from the domain.
- **One table, one row per kind:** `DesignRiskKinds.Of(kind)` gives a `DesignRiskKindRow`: the fact it needs (`KnownPipeFacts.None` when it needs none), its title, summary and pages. It replaces the finder's two tables of needed facts (`Needs`, `NeedlessNeeds`) and the World module's `DesignRiskTexts` and `DesignRiskText`. `DesignRiskKinds.NotCheckedBecause(fact)` holds the three not-checked texts, one per missing fact.
- **One finder result:** `DesignRiskReport` is back to `Risks` and `Unchecked`. `DesignRisks.Find` works out the kinds left out from the table, and the needless checks yield into the same stream as the others, so the same left-out filter applies. The finder's rules stay: a pump on a gas line is never also *a pump that lifts nothing*, and an unpowered pump is judged as if it had power for that kind.
- **The answer, unchanged:** `SnapshotDesignRisks.For` splits the one list into today's two halves by kind. Two API-side enums, `DesignRiskKind` (the 13) and `NeedlessPartKind` (the 2), in `World/DesignRisks`, keep the OpenAPI schemas as they were; a domain kind goes to the half whose enum has a member of its name. `api/openapi.json` is byte-identical after a build.

## Tests

- **Hand-made layouts (seam 1), new `DesignRiskKindsTests` (BR-A24):** every kind has a title, summary and pages (one case per enum member, so a kind without a row fails); a layout that lacks pump direction, pump power and valve direction, or gases leaves out exactly the kinds that need it, needless kinds included, with that fact as the reason.
- **`PumpOnAGasLineTests`, `PumpThatLiftsNothingTests`** keep their cases and read `report.Risks` and `report.Unchecked`. A pump on a gas line is not also *a pump that lifts nothing*, and an unpowered pump is both *a pump without power* and *a pump that lifts nothing*, as before. `FeedLineTests` and `HeapTests` already read the one list.
- **Pipe Test World (seam 2):** `DesignRisksTests` and `NeedlessPartsTests` keep every case, with new `using`s and two theories taking the kind's name: the same kinds and pieces, through `SnapshotDesignRisks.For`. They merge in #244, when the answer does.
- **API (seam 3):** `WorldDesignRiskApiTests` untouched.

## Technical choices to overrule

- **API-side enums named like the domain's,** `World.DesignRisks.DesignRiskKind` and `NeedlessPartKind`, so the schema names and members stay as they are. They live until #244 answers with the one kind. Inside `namespace SatisfactoryLedger.World.DesignRisks` the local `DesignRiskKind` wins over the domain's; `SnapshotDesignRisks` names the domain's `FoundKind` with an alias.
- **The split goes by member name** (`Enum.TryParse(kind.ToString(), …)`), not by a list of needless kinds: the domain has no group to ask, as the spec says.
- **The two API-side enums are `internal`,** like the response records (the architecture tests keep a module's types internal). Two World `[Theory]` tests take their kind as `nameof(DesignRiskKind.PumpBuiltBackwards)` and `Enum.Parse` it, since a public test method can't take an internal type (CS0051).
- **The table is a `switch` expression with a throwing default,** like the texts before it. C# doesn't check a switch over an enum for completeness, so the test over every member is what fails for a kind without a row.
- **The row record is named `DesignRiskKindRow`,** after the ticket's "one row per kind".

## Design

The `DesignRisks` finder in `World.Domain/Pipes` owns the concept; its interface narrows: `DesignRiskReport` loses two members and the domain loses two types, and it gains `DesignRiskKinds.Of` and `NotCheckedBecause`, which the World module reads instead of its own texts. Adding a kind is now one enum member, one row and its check (and, until #244, one member in the API-side enum of its half). Deletion test: delete `DesignRiskKinds` and the facts each kind needs, the texts and the not-checked reasons reappear in two modules, as they were; delete the API-side enums and the schema changes, so they earn their keep until #244.

**Files:** `World.Domain/Pipes/{DesignRiskKind,DesignRiskKinds,DesignRiskKindRow,DesignRiskReport,DesignRisks}.cs` (deleted: `NeedlessPart.cs`, `NeedlessPartKind.cs`); `World/DesignRisks/{DesignRiskKind,NeedlessPartKind,SnapshotDesignRisks,DesignRiskKindResponse,NeedlessPartKindResponse,NeedlessPartResponse}.cs` (deleted: `DesignRiskText.cs`, `DesignRiskTexts.cs`); `World.Domain.Tests/Pipes/{DesignRiskKindsTests,PumpOnAGasLineTests,PumpThatLiftsNothingTests}.cs`; `World.Tests/{DesignRisksTests,NeedlessPartsTests}.cs`; `docs/guide/primer.md`; this log.

## .NET points

- **The OpenAPI schema is named after the .NET type,** namespace left out, so a response's enum and its members are the contract. Springdoc does the same with simple class names.
- **`Enum.TryParse` maps one enum to another by name** and returns `false` where Java's `Enum.valueOf` throws.
- **`nameof(DesignRiskKind.PumpBuiltBackwards)` is a compile-time constant,** so it goes into an attribute like `[InlineData]` and breaks the build when the member is renamed; a string literal wouldn't. Java's annotations take only literals and constants, with no `nameof`.
- **`TheoryData<KnownPipeFacts, DesignRiskKind[]>`** with collection-initializer pairs `{ fact, [kinds] }` is xUnit's typed `@MethodSource`: JUnit's `Stream<Arguments>` without the casts.
- **A type in the current namespace beats a `using` import,** and a `using` alias beats both: the World tests import `SecondaryOutputPlacement` by alias rather than the whole domain namespace, whose `DesignRiskKind` would clash with the API-side one (CS0104).
