# The test worlds share no route cache

A test-only step for #485: 15 `TruckTestWorld*` tests failed once and passed the next run.

- **The cause:** xUnit runs test classes side by side, and they all read one static `VehiclePathLayout`. Its `RouteOf` keeps the routes it found in a plain `Dictionary`, which two threads may not fill at once. Eight threads asking one fresh layout for its routes gave the same error. `RailTestWorld` had the same flaw through `RailLayout.RouteOf`, though it hadn't failed yet.
- **The fix:** `TruckTestWorld.Layout` and `RailTestWorld.Layout` hold a `ThreadLocal<T>`, so each thread builds a layout of its own. The save is still read once for all of them.
- **`TestWorldLayoutTests`** checks that two threads get two layouts, and one thread the same one each time.
- **.NET:** `ThreadLocal<T>` is Java's `ThreadLocal.withInitial(...)`; see the primer.

## Technical choices to overrule

- **The app's code stays as it is.** Every place in `src` that builds a layout uses it within that one call and drops it, so no two threads ever ask the same one. A `ConcurrentDictionary` there would guard against something only the tests did.
- **Per thread, not per test class:** the tests read `Layout` as before. It holds as long as they stay synchronous: after an `await`, a test may go on on another thread, with another layout.
