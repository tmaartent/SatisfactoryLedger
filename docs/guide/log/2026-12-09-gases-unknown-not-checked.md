# Not checked without the gases fact

Ticket #255 of spec #254, branch `feat/255-gases-unknown` (onto `feat/gas-line`). A bug fix: the failing test came first in a `test:` commit, the fix in its own `fix:` commit.

## What was built

- **13 kinds need the gases fact.** Every kind that leaves out gas lines now has `KnownPipeFacts.Gases` among what it needs. On a snapshot without the fact only *a pump built backwards*, *a valve built backwards* and *a split with an unlimited branch* still run; the other 13 are not checked.
- **A reason names every fact a kind lacks.** One missing fact gives the old sentence word for word. Several give one sentence, in the order pump direction, pumps' power and valves' direction, gases: "The snapshot doesn't say which way its pumps push, nor which fluids are gases: import the save again to check this."
- **What's stored per unchecked kind is what's missing**, not everything the kind needs. *Near the limit* needs pump direction and gases; on a snapshot with gases but no pump data its reason names only pump direction, as before.
- **A secondary output fed back on a gas line isn't flagged.** BR-A24 said so (PR #253), but the check had no gas guard: "33 Wrong" filled with nitrogen still reported it.
- **No head lift status on the map or the 3D view without the gases fact**, as without pump data.

## How

| File | Change |
|---|---|
| `src/Modules/World/SatisfactoryLedger.World.Domain/Pipes/DesignRiskKinds.cs` | `| KnownPipeFacts.Gases` on ten rows; the three reason constants became one table of "what the snapshot doesn't say" per fact, joined in its order by `NotCheckedBecause`. |
| `src/Modules/World/SatisfactoryLedger.World.Domain/Pipes/DesignRisks.cs` | `Find` stores `Needs & ~layout.Known`; `SecondaryOutputRisks` stops before *fed back* on a network where any part carries gas. |
| `src/Modules/World/SatisfactoryLedger.World/Map/PipeHeadLifts.cs` | `Of` returns no statuses when `Gases` is null. |
| `tests/SatisfactoryLedger.World.Tests/DesignRisksTests.cs` | The Pipe Test World without gases (the failing test), without pumps and gases (one reason naming both), and "33 Wrong" on a gas line. |
| `tests/SatisfactoryLedger.World.Tests/HeadLiftMapTests.cs`, `NeedlessPartsTests.cs` | No head lift without gases; the exact gases reason. |
| `tests/SatisfactoryLedger.World.Domain.Tests/Pipes/DesignRiskKindsTests.cs` | 13 kinds need gases; a kind lacking two facts stores both and nothing else; the reason for one, two and three facts. |
| `tests/SatisfactoryLedger.Api.IntegrationTests/World/WorldDesignRiskApiTests.cs` | The snapshot stored without gases lists all 13 kinds not checked. |

## Design

- **Owner of the concept:** the kinds' table, `DesignRiskKinds` in World.Domain, decides what each kind needs and how a lack is worded. `DesignRisks.Find` only subtracts what the layout knows.
- **Interface:** unchanged. `NotCheckedBecause(KnownPipeFacts)` takes the same type and now accepts a combination; `DesignRiskReport.Unchecked` keeps its type, with narrower values.
- **Deletion test:** nothing new to delete. The fact table replaces three constants and a switch; deleting it would bring back a switch that throws on any combination.
- **The gas guard** sits with the other per-network gas checks (`Parts.Any(part => part.CarriesGas)`, as for the heap and the full line). #257 moves them all to the pipe network module.

## .NET points worth noticing

- **A set difference on `[Flags]`**: `needs & ~known` is Java's `EnumSet.removeAll`. `HasFlag` answers only "all present?", which is why the old code stored the whole `Needs`. See the primer.
- **`yield break`** ends an iterator early, where Java would return an empty stream from a helper. See the primer.
- **`string.Join(", nor ", …)`** is `String.join` in Java; with one item it returns that item alone, so the one-fact sentence comes out unchanged without a special case.

## Technical choices to overrule

- **The wording for several facts**: the facts joined with ", nor " in one sentence ("doesn't say which way its pumps push, nor which fluids are gases"). The spec fixed the order, not the joiner.
- **`NotCheckedBecause` throws** on `None` or on a bit no fact names, as the old switch threw on anything unknown.
- **The fed-back guard** asks whether any part of the network carries gas, the same question the heap and full-line checks ask, rather than waiting for #257's network module.

## BR-A24's wording

BR-A24 reads as PR #253 left it, and the build agrees with it, *a secondary output fed back* included now that it has its guard. One phrase is looser than the code: "says why: the one fact it needs that the snapshot lacks". A kind can now lack two; the rule's next sentence ("a kind that lacks more than one fact names each in one reason") covers that, so it was left alone.
