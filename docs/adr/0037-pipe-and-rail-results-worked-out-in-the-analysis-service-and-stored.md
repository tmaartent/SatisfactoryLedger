# ADR-0037: Pipe and rail results worked out in the analysis service, and stored

- **Status:** Accepted
- **Date:** 2026-12-15
- **Amends:** [ADR-0018](0018-analysis-as-a-separate-service-over-rabbitmq.md): the service now also gets narrow pipe and rail documents, and does three jobs per snapshot.

## Context
The pipe results (the pipe design risks of BR-A24 and BR-A25, the head lift per pipe of BR-A22) and the rail results (the rails, the train risks of BR-A27, the rail design risks of BR-A26) were worked out on request: each view loaded the whole snapshot document and ran the rules again. On the owner's world ("Desert Start Cleaned", 39 MB, 3,688 tracks, 31 trains) the Pipe design tab took about 8.8 s and the Rail design tab about 8.2 s, every time. A snapshot never changes (ADR-0016), and its results change only when a rule does. The flow analysis already solved this (ADR-0017, ADR-0018). Decided with the owner in spec #310.

## Decision
- **Worked out in the analysis service, once per snapshot.** The same `SnapshotImported` event as the flow analysis, on import and at startup, starts **three independent jobs** in the service: the flow analysis, the pipes and the rails. They run side by side for the one snapshot, each fetching its own document, computing, and putting back its own result or the reason it failed. A failure in one doesn't stop the others. The service still takes one snapshot at a time (ADR-0018's step 153 amendment).
- **Narrow documents, exactly like the flow network** (claim check): World serves a **rails document** (the snapshot's rail part) and a **pipe layout document** under `/internal/world/…`. The service never gets the snapshot document. The rules stay in World.Domain; the service reaches them through `World.Results`, which both World and the service reference, as the service reaches the solver through `World.Simulation`.
- **Results are documents of our own** in `World.Contracts` (`RailsResult`, `PipeResult`), versioned, not the HTTP answers; World turns a stored result into today's answer.
- **Stored apart from the flow analysis:** a row per snapshot and kind (`snapshot_results`, key snapshot and kind), with its status (pending, ready, failed with the reason), the kind's version, when it was worked out, how long it took, and the result. The import stores a pending row per kind with the snapshot and the message, in one transaction (the outbox).
- **One version per kind**, raised by a change that changes that kind's results. At startup World sends the event again for each snapshot with its analysis or any kind missing, failed or of an older version.
- **A job whose kind is current does nothing:** World's internal GET of a job's document answers *204 No Content* when that kind's stored result is ready and of the current version, and the job stops there. The flow network's GET does the same for the analysis, so a snapshot sent again for its rails isn't simulated again.
- **The endpoints read only the stored row:** *202 Accepted* with the status while pending, today's answer when ready, a problem with the reason when failed, as the analysis endpoints do. They don't load the snapshot document. An answer that finds no row, or one of an older version, sends the event again.

## Alternatives considered
- **A queue or message per kind:** each kind its own listener, so a slow kind never waits for another snapshot's other kinds. More wiring in World's routing and in the service, and three messages per import; the one event of the spec is simpler, and one snapshot at a time keeps the memory of a big world bounded.
- **Wolverine's separated handlers** (`MultipleHandlerBehavior.Separated`): one handler class per kind for the one message. Wolverine then forwards a message from the RabbitMQ listener to a local queue per handler, held in memory, which loses the inline delivery's ack-after-done (ADR-0018, step 153).
- **The message says which kinds to work out:** the event would no longer be the same for import and startup, and a kind that became current between sending and handling would be worked out again. Asking World when the job starts is always up to date.
- **Storing the HTTP answers:** an endpoint would only copy it, but every change to an answer's shape would need a new version and a recompute.
- **Columns per kind in the analysis table:** one row per snapshot, but the kinds couldn't be pending, ready or failed on their own.

## Consequences
- The three jobs of one snapshot run in parallel, so a snapshot takes about as long as its slowest kind, not their sum. A retry after World couldn't be reached runs the whole message again; the current kinds then do nothing.
- A rule change that changes a kind's results raises that kind's version, and every snapshot is worked out again for that kind at the next start.
- The rails, rail-design-risks and design-risks answers have a 202 and a problem in the API contract, and the pages say while the rails or the pipes are being worked out.
- **The map stays worked out on request** but takes the head lifts from the stored pipe result: without them while the pipes are pending or failed. Since 2026-12-17 it also carries the rail layout's shapes, worked out from the snapshot, while the blocks stay in the stored rails (ADR-0024's amendment of that date). Its answer has no status, so the map page learns the pipes are ready from the design-risks answer and asks for the map again then.
- A factory's design risks tile says the pipes are being worked out, or that they failed, instead of a count that could be read as "none".
- #313 stored the rails; #314 added the pipes as a second kind of the same row, job and startup re-queue (`pipe-layout-document`, `pipes`, `pipes/failure` under `/internal/world/snapshots/{id}/`).

## Amendment (2026-12-21, #388): a fourth kind, the vehicles
Decided with the owner on #388. The vehicles (BR-A29, BR-A30) follow the rails exactly:
- **A fourth job and kind, `vehicles`:** World serves a **vehicle path layout document** (`VehiclePathLayoutDocument`, the snapshot's vehicle path part) under `/internal/world/…`; the job reaches the rules through `World.Results` and stores a `VehiclePathsResult` in `snapshot_results`, with its own version and the same startup re-queue. `SnapshotImported` now starts four independent jobs.
- **The endpoints read only the stored row:** `GET …/snapshots/{id}/vehicles` and `…/vehicle-path-design-risks` answer 202 while pending and a problem when failed. The map's vehicle path shapes are worked out on request, as the rails' are.
- **One risk needs the flow analysis:** *fuel stop can't keep up* compares a station's fuel need with what its belts could bring if it took all it was offered (BR-A30). The flow analysis works that figure out and stores it per truck station, with why it is unreliable if it is (amended 2026-12-23), next to BR-A28's supply, which stays as it is. The vehicles job stores each station's need; the `/vehicles` answer compares the two when it answers. A station whose need an unreliable figure doesn't cover is *not checked*. Until the flow analysis is ready, that one kind is *not checked*, and the others are unaffected. The jobs stay independent: no job waits for another.

## Amendment (2026-12-24, #454): the flow analysis is a kind too
Decided with the owner in the architecture review of 2026-12-24, card 4. The flow analysis kept its own table (ADR-0017) and its own copy of the rules above, and the copy drifted: an answer that found the analysis outdated sent the event again at every poll, where a kind is marked pending and sent once.
- **The flow analysis is stored as one more kind** in `snapshot_results`, with `AnalysisDocument`'s version as the kind's. `world.snapshot_analyses` goes; its migration copies the rows, so no snapshot is worked out again for it.
- **The same rules as every kind:** stored, read and asked again through one module. An answer that finds it missing, failed or outdated marks it pending and sends the event once, through the outbox. The flow network's GET still answers *204 No Content* when it is current.
- **The decision above, *stored apart from the flow analysis*, no longer holds.** Everything else in ADR-0017 does: one document per snapshot holding the simulation's result, read through one reader, and the tests reading stored analyses from fixtures.

## Amendment (2026-12-25, #477): a fifth kind, the drones
The drones follow the rails and the vehicles:
- **A fifth job and kind, `drones`:** World serves a **drones document** (`DronesDocument`, the snapshot's ports and drones, with for each port whether it can refuel and has cargo to send, which World works out from the lines into it, and the speeds of the fuels) under `/internal/world/…`; the job reaches the rules through `World.Results` and stores a `DronesResult` in `snapshot_results`, with its own version and the same startup re-queue. `SnapshotImported` now starts five independent jobs, and the drones wait for none of the others.
- **The endpoint reads only the stored row:** `GET …/snapshots/{id}/drones` answers 202 while pending and a problem when failed. It holds the drones with both ends of their flight, the ports, and where a drone was queueing and for how long. Since #479 it also holds the drone risks (BR-A31), one list that the drones and ports point into. Since #481 a risk can carry numbers, and a kind says per port why it wasn't checked.
- **A snapshot from before version 22** has no drones part: its result says the drones weren't read, and the page asks to import the save again.
- **What a drone port burns stays in the flow network** (BR-A16), worked out on request by the same `DroneLayout` the job uses, so the flow analysis doesn't wait for the drones either.

## Amendment (2026-12-31, #568): a sixth kind, power
[ADR-0040](0040-power-as-a-sixth-stored-result-that-follows-the-factories.md) adds the kind `power`. It is the first that also depends on the factories: it is outdated when they change too, is then worked out again when it's asked for, and answers with its previous figures until that is done. The pipe and drone documents say whether a pump or port has power by its grid, not only by its wire.

## Amendment (2027-01-02): one question for whether a result still holds
Every reader asks the stored results whether a result **holds**: it is worked out, ready or failed, by the kind's current version. The arrangement was the one reader that took a ready result of any version; it no longer does (ADR-0027). A failure stored without a version, from before versions were kept with failures, no longer counts as a failure to show: it is worked out again. The second reason to be outdated, for `power` (ADR-0040), joins this question in #580.
