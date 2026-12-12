# 2026-12-12 · Rails: *doesn't fit after a path signal* only where the tail holds someone up

The owner, 2026-12-12, on PR #302, with a screenshot of a big junction by a station: it is very hard to make every train fit everywhere, so what is the risk where there is no room? A train stopped in the room after a path block keeps its tail in the junction; that only matters when the train really stops there and another train needs the part of the junction its tail stands on. The owner asked to count first, counting only paths that cross or merge with the tail. A throwaway probe on "Desert Start Cleaned" left 2 of 46 signals (43 had no other train touching the tail), and the owner chose to build it.

## The rule

A too-long train at a signal is a risk only when both hold:

1. **It stops in the room**: the room ends where the train docks (`Room.Ahead` is none), or another train's route uses the block it waits to enter (`Room.Ahead`).
2. **Its tail is in someone's way**: another train's route runs over a track of the tail inside the path block, or over a track that crosses one at grade, and doesn't go on into the same room. A train following into the room waits for the room anyway, so the tail costs it nothing.

On the owner's world: 2 signals remain (2787, -2323 with 3 trains; -752, -563 with its one 80 m train, whose tail reaches back to where *Aluminium Casings 1* crosses; the 64 m trains' shorter tails don't). `TrainRisks.Find` takes 1.3 s there in a Debug build, most of it predicting the routes.

## What was built

- **`Room.Ahead`** (and `TrainStanding.Ahead`): the block the route enters after the room, none when the room ends at the leg's end. `RouteSteps.RoomAfter` knows it, so nothing later has to find the leg again.
- **`JunctionTraffic`** (`World.Domain/Rails`): built once per `PathSignalRoom.Risks` from every routed train's tracks. `HeldUpBy(train, standing)` is the rule above. Each tail track's crossing tracks are worked out once against the whole layout and kept (`CrossersOf`), so 159 standings × 30 trains don't redo the geometry.
- **`TrackCrossings.Cross(line, otherLine)`**: the at-grade crossing test, moved out of `SignalPatterns` (where *path signal where a block signal would do* used it privately), which now calls it.
- **Not for passing lanes**: there the tail always stands on the single track the oncoming train needs, so *doesn't fit in a passing lane* is unchanged.

Tests, `DoesNotFitAfterPathSignalTests`: the junction fixture now has the traffic the rule needs, a short Shuttle on the same route (it uses the block ahead) and Cross Express, whose loop crosses the path block's track at grade. New:
- `A_tail_no_other_train_crosses_holds_nobody_up`;
- `A_train_that_follows_into_the_same_room_is_held_up_by_the_full_room_not_by_the_tail`;
- `A_train_nothing_can_hold_up_ahead_of_the_room_never_stops_in_it`;
- `A_train_on_another_way_through_the_junction_that_runs_over_the_tails_track_is_held_up_by_it` (a branch leaving at the end of the path block's track);
- the own-stop test now also says it stands there with nothing ahead.

`RailsTests`'s standing test lost its risk check: its world has one train, so rightly no risk; the passing-lane endpoint test still covers a risk's mapping.

## The prototype it made unneeded

The throwaway branch `proto/train-risk-list` (pushed, not merged) holds a prototype of all train risks listed across trains, in three variants (worst first; by kind as tables; ranked rings on the map), made when 46 risks were left. With 2 left, the owner judged a list across trains no longer needed; the branch stays as the record.

## .NET points worth noticing

- **`TryGetValue` with `out` and a cache in one line**: `lines.TryGetValue(track, out var line) ? line : lines[track] = track.Polyline()`. An assignment is an expression in C# (as in Java), so the cache fill returns the value. Java would write `map.computeIfAbsent(track, Track::polyline)`; .NET's `Dictionary` has no such method, so this pattern is the usual stand-in.
- **A record's positional parameter added at the end** (`Block? Ahead`) breaks every `new TrainStanding(...)` call at compile time, which found the one place that builds it. Java records behave the same.
- **`HashSet<T>.Overlaps`** is Java's `!Collections.disjoint(a, b)`.

## Technical choices to overrule

- **Crossing is tested against any track**, not only the path block's: the domain's blocks don't join tracks that merely cross, though the game counts them as meeting. Crossings within 0.5 m of a track end don't count (that is a joint or a switch), the same test the design risk uses.
- **"Held ahead" counts any other train using the block ahead**, even one that never stops there.
- **Each train is judged on its own tail**: in one risk, a 64 m train whose shorter tail stays clear of the crossing isn't named, while the 80 m train beside it is.
- **A switch that only splits** (tracks meeting at a joint, not crossing) counts only through a shared track; whether the game blocks the start of the other branch is untested in the game.
