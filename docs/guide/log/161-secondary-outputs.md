# Step 161 · A secondary output not at the bottom, fed back; the probe retires

Ticket #156, the last of the spec *Pipe design risks: the first twelve checks* (#133). Branch `feat/secondary-outputs`, on top of #155's (`feat/layout-checks`).

## What was built

The last two design risks, and the end of the pipe probe:

- **A secondary output not at the bottom** (VIP, p. 16): a machine's secondary output is judged at the first junction its own pipe reaches, never back through a pump, against the arms there that carry another source of its liquid. Higher, it **comes last**; level within 0.5 m, it **shares evenly** (`Placement` in the response). Further along a line its liquid is already in, nothing is judged; an arm that also reaches the secondary output itself is a loop. Not on a gas line.
- **A secondary output fed back** (p. 14): a network where a secondary output and another source of its fluid together put in more than its inputs take, on paper, unless every secondary output there comes in at the bottom: then the other source gives way, not the machine.
- **The probe is gone:** `tools/SatisfactoryLedger.PipeProbe`, its skill and its `InternalsVisibleTo` grants. The step logs 151 and 152 keep its story; the prototype branch keeps a copy.

On the pipe test world: "byproduct VIP top" comes last, "byproduct VIP level" shares evenly, "byproduct VIP right" doesn't hit; "33 Wrong" hits both; "33 right" and "byproduct VIP level" aren't fed back. Through the API, with the game's Docs file, every one of the twelve kinds hits on the test world.

## The owner's world: the endpoint beside the probe's last run

`Desert Start Cleaned_autosave_1`, imported with the Docs file; all / on connected networks:

| Kind | Endpoint | Probe |
|---|---|---|
| A full line with no loop back | 18 / 18 | 18 |
| Near the limit | 3 / 3 | 3 |
| Buffers in a row | 24 / 2 | 28 before #154's "every path" and gas rule; 2 connected in the prototype |
| A secondary output fed back | 1 / 1 | 1 (the Quantum Encoders' Dark Matter Residue) |
| A secondary output not at the bottom | 0 | 0 |
| A split with an unlimited branch | 8 / 0 | 8, all unconnected |
| A feed pipe below the input | 12 / 0 | 12, all unconnected |
| A fluid buffer on a gas line | 7 / 3 | 4 networks: the probe counted networks, the endpoint buffers |
| A pump without power | 4 / 4 | 4: on networks with a machine but nothing feeding them, so connected by the owner's definition |
| A buffer too high to fill | 0 | 0 (the 24 counted earlier were buffer lift's, dropped on #129) |

## How

- `PipeEnd` gains the **fluid** it puts in or takes, its **rate** on paper either way, and whether it's a **secondary output** (a machine's output that isn't its recipe's first, main product). `PipeLayout` gains each pipe's **end height** beside each piece it touches, so a junction's arms can be compared.
- The pipe test world gets a catalog of its own: the test catalog plus the refinery recipes it runs (Plastic, Alternate: Heavy Oil Residue, Residual Fuel, Petroleum Coke), so the Development world's stored analysis stays as it is.

## Technical choices to overrule

- **0.01 m³/min of slack** before "put in" counts as more than "taken": a clock the game shows as 58.3333 % takes 34.998 m³/min where the player matched 35 ("byproduct VIP level").
- **An arm with only another secondary output isn't compared:** two secondary outputs meeting each other aren't the case the manual draws (a secondary output against the main supply).
- **Rule 33 is judged on gas lines too,** where no secondary output can come in "at the bottom": the Quantum Encoders' Dark Matter Residue is its one hit on the owner's world.

## Review

- **Spec:** a machine taking two fluids (a Blender on Diluted Fuel: Heavy Oil Residue and Water) had one fluid on both its input pipes, so one network's "taken" lost it: an end's fluid is now the one its own network holds or is put into (`NetworkFluids`). A secondary output met by several lower or level arms gave one hit per arm: one verdict now, *comes last* as soon as one other source comes in lower, with how many other sources it meets. Log 151 says the probe is retired; the test comments too.
- **Standards:** the glossary gets *comes last / shares evenly*; the Catalog project's comment for the probe goes; a summed rate is one helper (`Total`).

## Design

- **The module that owns the concept:** the World domain (`DesignRisks`), complete for #133. **The interface changes:** `DesignRisk` gains its `Placement`, `PipeEnd` its fluid and whether it's a secondary output, `PipeLayout` the end heights.
- **Deletion test:** the probe failed it once the endpoint answered every question it did; it's deleted. `NetworkView.SecondaryOutputEntries` serves both secondary-output checks: rule 33 asks it which come in lowest.

## .NET points

| .NET / C# | Java / Spring |
|---|---|
| **`record … with { Recipes = [.. original.Recipes, new(…)] }`** builds a catalog that's the shared one plus a few recipes, without touching the shared one. | A builder copy (`toBuilder()`), or a constructor call that repeats every field. |
