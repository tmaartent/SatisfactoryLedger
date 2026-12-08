# Step 177 · The Pipe Test World with the overflow builds

Test-only (#226, spec #225). The fixture save is replaced by the owner's current Pipe Test World (saved 2026-12-08 16:38), which adds the overflow builds `OF 0`, `OF 2`, `OF 4`, `OF 8`, `OF 13` and `VOP` that the feed-line and heap tickets test against. It goes first so no two tickets change the binary.

- **One physical copy.** `tests/SatisfactoryLedger.World.SaveFile.Tests/Fixtures/PipeTestWorld.sav` is overwritten; World.Tests, World.Simulation.Tests and Api.IntegrationTests link it from there. The save grew from 929 to 1,099 buildables and from 38 to 44 signs.
- **New test** `PipeTestWorldTests.An_overflow_build_s_sign_finds_its_pipe_network`: each of the six signs exists once and has a pipe network within 25 m (`PipeTestWorld.Network`). Red on the old save, green on the new.
- **Every BR-A24 test, the head-lift map tests, the save-file tests and the design-risk API tests pass unchanged**, including the "every kind hits" check, except one pinned stock:
- **`SaveFileReaderTests.A_fluid_buffer_on_the_pipe_network_numbered_0_holds_its_fluid`: 64 → 56 m³.** Same build: `Build_PipeStorageTank_C_2147399611` keeps its id and its position (-309567.6, -94752.9, -1610.7) in both saves, and it still reads as water. Only its fill level moved (63.884 → 56.030 m³), because the game ran between the two saves. That is game state, not a change in what the reader does, so the pinned value follows it.
- **No stored analyses to regenerate.** `TestWorldAnalysis.json` and `WithGeneratorsAnalysis.json` come from the Development and Generators saves; World.Simulation.Tests links the pipe fixture but no test there reads it.
- **The recorded e2e answers are not re-recorded.** `web/e2e/fixtures/api.json` holds a snapshot of the old pipe world; nothing visible changes in this step, and the tickets that change the Pipe design tab re-record it.

## Technical choices to overrule

- The new test lives in its own class, `PipeTestWorldTests`, with no `Rule` trait: it checks the fixture, not a business rule.
- The pinned buffer stock was updated (64 → 56) rather than replaced by an "any water" assertion, so the test keeps catching a wrong fill level.
