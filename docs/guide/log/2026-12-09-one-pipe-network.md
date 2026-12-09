# One pipe network that knows whether it is a gas line

Ticket #257 of spec #254, branch `feat/257-pipe-network` from `feat/gas-line`. A refactor: the owner sees no change, and the Pipe Test World and the API answer are unchanged. Two `test:` commits come first.

## What was built

- **A pipe network module**, `PipeNetwork` in World.Domain (`src/Modules/World/SatisfactoryLedger.World.Domain/Pipes/PipeNetwork.cs`). It replaces the design risks' private `NetworkView`.
  - **It knows once whether it is a gas line** (`IsGasLine`). The checks ask the network, not each part: the thirteen `CarriesGas` tests on parts are now one `IsGasLine` per check.
  - **It holds the walks the checks share:** by pump direction (`FirstJunction`), by the sides of a junction (`Side`), and the plain walks under them (`Reached`, `Walk`, `BreadthFirst`).
  - **And what the checks read about a network:** its parts and ends, what is fed, what puts into a pipe, what it puts in, its machines, whether it is unconnected, whether it is a tree.
- **A part's gas flag is gone.** `PipePart.CarriesGas` had no reader after the move. The translation from the snapshot now tells each network whether it is a gas line: `PipeLayout.Networks` holds `(Pieces, IsGasLine)` pairs. `PipePiece.CarriesGas` stays: the head lift walk reads it, and the map uses it.
- **The checks stay in `DesignRisks`**, now as static methods taking the network. Splitting them into a file each was left out, as the ticket says.
- **The checks' per-network caches** (the feed line dips, the heaps, the full tree's trunk, the hops from an output) were lazy properties on the view. They are now worked out once per network at the start of the part checks, or inside the one check that uses them.

## Tests

- **The hand-made layout tests per kind stay green**, with no edit to what they assert. The hand-made layout's `gas:` flags now make the network a gas line when any of its parts has one.
- **A gas line case for each kind that lacked one** (`tests/SatisfactoryLedger.World.Domain.Tests/Pipes/GasLineTests.cs`): near the limit, a buffer too high to fill, buffers in a row, a secondary output not at the bottom, a secondary output fed back and a full line with no loop back. Each line is built once and reported as a liquid line, then not reported as a gas line, so each gas case is known to bite. *A fluid buffer on a gas line* gets its liquid counterpart. The hand-made layout gained buffers, Mk.2 pipes, rates, fluids, secondary outputs and end heights to build them.
- **Story 3 of #254 has its test:** "20 wrong", emptied and fed by a machine whose recipe makes nitrogen, has only *a fluid buffer on a gas line* (`DesignRisksTests`). The recipe is in the Pipe Test World's catalog. A snapshot keeps only the recipes its machines use, so the test helper also copies it into the snapshot. Changing the recipe to make water fails the test.
- `check.sh dotnet`: build and all tests green, the API integration tests included.

## Design

- **Module:** `PipeNetwork`, `internal` to World.Domain, beside the design risks that use it. Its only caller is `DesignRisks.Find`, which builds one per network with `PipeNetwork.Of(layout)`.
- **Interface:** the design risks' entry point is unchanged (`DesignRisks.Find`: a layout in, the design risks and the kinds not checked out). `PipeLayout` changes shape: each network carries whether it is a gas line, and `PipePart` loses `CarriesGas`. Its two builders changed: the translation (`SnapshotDesignRisks.LayoutOf`, from `PipeHeadLifts.CarryingGas`) and the test `HandMadeLayout`.
- **Deletion test:** delete `PipeNetwork` and the gas question goes back onto every part. That brings back the flag on `PipePart`, and thirteen checks that each have to remember to ask. #255 found one that had forgotten (*a secondary output fed back*). That part earns its place.
  - **The walks** were already shared inside the old `NetworkView`. Moving them here gains no reuse today; it gives a new kind one place to find them. So the module is less deep than its member count suggests: about twenty members, most of them reads.
  - **No seam:** there is one adapter and nothing varies, so it is an `internal` class, tested through `DesignRisks.Find`, not an interface.

## .NET points worth noticing

- **An indexer** (`public PipePart this[BuildableId piece]`) lets a check write `network[piece]`, as on a dictionary. Java has no operator overloading, so it would be `network.part(piece)`. See the primer.
- **`[NotNullWhen(true)]`** on `TryGetPart`'s `out` parameter tells the null analysis that the part isn't null when the method returns `true`, as `Dictionary.TryGetValue` does. See the primer.
- **Named tuple elements in a record's parameter:** `IReadOnlyList<(IReadOnlySet<BuildableId> Pieces, bool IsGasLine)> Networks` lets `network.Pieces` and `network.IsGasLine` be read by name. The names are compile-time only, as in `Links`'s `(A, B)`. A Java record would need a small record type of its own.
- **An `internal` class behind a `public` static class:** `DesignRisks` is public, `PipeNetwork` isn't, and private methods of a public class may take an internal type. Java's package-private class is the same idea, but `internal` means the whole assembly (the Maven module), not the package.

## Technical choices to overrule

- **The module's name, `PipeNetwork`**, after the glossary's *Pipe network*, and its member `IsGasLine`, after *Gas line*.
- **`PipeLayout.Networks` as a list of `(Pieces, IsGasLine)` tuples**, not a record of its own, following `Links`' tuples.
- **`PipePart.CarriesGas` removed;** `PipePiece.CarriesGas` kept, since the head lift walk reads it for the map too (card 3 merges the two).
- **The checks' caches worked out eagerly per network** in place of the lazy properties. The heaps and the full tree's trunk were worked out for every network before too. The feed line dips are now worked out for every liquid network, where before only a network with a pipe segment asked for them.
- **The hand-made layout makes a network a gas line when any part was built with `gas: true`**, rather than a new `GasLine()` call, so the existing tests needed no edit.
- **Story 3's recipe is a test recipe** (Recipe_Test_NitrogenFromWater_C, a refinery turning water into nitrogen). It isn't a recipe in the game: the model only needs a machine whose recipe puts out a gas.
- **`OneFluidPutOutBy` stays in `PipeHeadLifts`** (#256's open choice). It reads the snapshot's buildings, which belong to the translation, not to this domain module.
