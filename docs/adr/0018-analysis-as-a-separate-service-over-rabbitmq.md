# ADR-0018: The analysis runs in a separate service, triggered over RabbitMQ

- **Status:** Accepted
- **Date:** 2026-11-06
- **Amends:** [ADR-0017](0017-snapshot-analysis-stored-and-computed-in-the-background.md): the storage stays, the in-process worker goes.

## Context
ADR-0017 stores each snapshot's analysis, computed by a worker in the API process. The analysis is a clear, separate job:
- one event starts it (a snapshot was imported);
- its input and output are documents;
- it takes seconds of CPU on a big world.

The project is also a learning project. Messaging and a second service, next to the modular monolith (ADR-0002), are worth seeing in a real case.

## Decision
We will run the analysis in its own service, `SatisfactoryLedger.AnalysisService`, triggered by a message over RabbitMQ:
- **World keeps the data.** Snapshots, factories, stored analyses (ADR-0017) and the findings API stay in World. The service owns no database: it's a stateless compute service.
- **The flow.**
  1. The import publishes `SnapshotImported { SnapshotId }`.
  2. The service fetches the snapshot's **flow network** from World's API.
  3. It simulates the network and sends the **analysis document** back to World's API, or the reason it failed.
  4. World stores it as before.
- **Messages stay small.** The documents (megabytes on a big world) go over HTTP, not through the broker (the *claim check* pattern).
- **Wolverine** (MIT) with its RabbitMQ transport. The import publishes through Wolverine's **transactional outbox** on PostgreSQL: the snapshot, its pending analysis and the message are stored in one transaction. A crash can't store a snapshot and lose its message.
- **The service-facing endpoints** live under `/internal/world/…`, outside the public OpenAPI contract. They have no authentication yet, because everything runs locally under Aspire. A real deployment would secure them, for example with a client certificate or a service token.
- **The shared code** is a library both use, `SatisfactoryLedger.World.Simulation`: the message, the flow network document, the analysis document, and the computation. It depends only on `World.Domain`. *Amended by [ADR-0026](0026-steady-state-as-a-sequence-of-linear-programmes.md): the message and documents moved to `World.Contracts`; `World.Simulation` is the solver, used by the analysis service only.*
- **At startup**, World still finds every snapshot without a current analysis (ADR-0017), and publishes `SnapshotImported` for each.
- **Aspire** starts RabbitMQ, the API and the service, and connects them. The service finds the API by service discovery.

## Alternatives considered
- **Keep the in-process worker (ADR-0017):** simpler, and enough for one player. It loses the showcase this decision is for.
- **MassTransit:** the most used .NET bus, but v9 is commercial and v8 only gets fixes until the end of 2026.
- **Plain RabbitMQ.Client:** shows the broker's basics without a framework, but the outbox and retries would be ours to write and test.
- **The service owns the analyses:** more independent, but a factory's findings also need World's factory definitions. That's more API calls or a second event stream.
- **The result as a message:** `AnalysisCompleted` with the 2.4 MB document would work, but large messages slow the broker and make retries heavy.
- **Sending the snapshot document instead of the flow network:** the service would then have to know the save format, the Catalog copy and the adapter's rules. The flow network is the narrower contract.

## Consequences
- Running the app needs RabbitMQ; Aspire starts it. The integration tests need it too: a RabbitMQ container, and the service running next to the API.
- Two deployables share one library. A change to the flow network or analysis document format is a change to both, and is versioned like the documents already are.
- The analysis version (ADR-0017) still decides when stored analyses are stale. It now lives in the shared library.
- One analysis at a time per service instance. More instances can listen on the same queue later.

## Amendment (2026-11-25, step 99): when World can't be reached
A test found that a message whose call to World failed after the World client's own retries (a few seconds) went to RabbitMQ's error queue at once: the snapshot stayed pending until the API restarted and queued it again. The owner chose retries in the service: such a message is tried again after 5 s, 30 s and 2 min, then every 5 minutes for an hour, before the error queue (`AnalysisService.AddAnalysisService`). Only failed calls to World count (an `HttpRequestException`, or Polly's rejection when a call times out or the circuit is open); the handlers catch what fails in their own work. The scheduled tries are kept in memory: a restart of the service loses them, and the API's queueing at startup is the net for that.

## Amendment (2026-12-07, step 153): how the service takes a message
Written down from the comment in `AnalysisService.AddAnalysisService`, before the comments go (ADR-0036).
- **Inline delivery.** The service listens to its queue with Wolverine's `ProcessInline()`: a message is handled as it arrives, and RabbitMQ gets its ack only once the handler is done. A crash during a simulation leaves the message on the queue, for the service's next start. Buffered delivery would take messages into the service's memory first, where a crash loses them. A message waiting for a scheduled retry (the amendment above) is held in memory, not on the queue; the API's queueing at startup covers that.
- **One snapshot at a time.** Inline also means the listener hands over one message at a time: a big world's simulation takes all of a core for seconds. More instances on the same queue are the way to more at once (Consequences).
- **Arrangements alike** (ADR-0027): their own queue, also inline, one run at a time, since a run takes up to its solver's time limit on all cores.

## Amendment (2026-12-15, #313): three jobs per snapshot
Amended by [ADR-0037](0037-pipe-and-rail-results-worked-out-in-the-analysis-service-and-stored.md): `SnapshotImported` now starts three independent jobs in the service, the flow analysis, the pipes and the rails, each with its own narrow document fetched from World and its own stored result. They run side by side for the one snapshot; the service still takes one snapshot at a time. A job whose result is current does nothing (World answers its document's GET with 204).
