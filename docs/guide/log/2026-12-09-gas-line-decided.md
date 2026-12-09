# A gas line, decided once, and not checked without the gases fact

Docs only, branch `docs/gas-line`. Card 4 of the architecture review of 2026-12-09, grilled with the owner.

## What changed

- **`GLOSSARY.md`**: a new term, **Gas line**: a pipe network that carries a gas, because one of its pieces holds one or, empty throughout, because what feeds it makes one. _Avoid_: gas network, gas pipe.
- **`docs/domain/business-rules.md`**:
  - **BR-A22:** an empty network is a gas line when anything that puts fluid into it puts out a gas as its one fluid. A misbuilt line fed both counts as gas. A snapshot that doesn't say which fluids are gases gets no head lift estimate, as one without pump data.
  - **BR-A24:** every kind that leaves out gas lines needs the gases fact and is not checked without it (13 of 16 kinds, up from 3; all but a pump or valve built backwards and a split with an unlimited branch). A kind that lacks more than one fact names each in one reason, in a fixed order.
- **BR-A24 also says** what the code already did: *a full line with no loop back* and *a secondary output fed back* leave out gas lines.
- **`docs/architecture/reviews/2026-12-09.md`**: card 4 is decided; card 5's status says where it was done.

## Why

- **Without the gases fact, no network counts as gas.** Only *buffers in a row*, *a fluid buffer on a gas line* and *a pump on a gas line* needed the fact. Ten kinds whose checks leave out gas lines ran on them as if they were liquid, and the map drew head lift on them. *Not checked* says the truth instead.
- **An empty gas line counted as liquid.** A nitrogen line saved before its extractor ran could come out short of head lift, with a pump that lifts nothing. The design risks already work out what feeds a network; only the gas decision ignored it.
- **Cost on the owner's world: none.** Both stored snapshots, *Desert Start Cleaned* and *Learning*, have the gases fact (counted read-only in the AppHost's database, 2026-12-09).
- **No new build in the game:** the rules decide how the ledger classifies a network, not how the game behaves. The tests use hand-made layouts and the Pipe Test World's "20 wrong" filled with nitrogen.
