# Step 142 · A start without a recipe says none is set (kept)

Issue #112, of spec #109 (ADR-0035): the judge's proposal 5 (step 137). Branch `feat/no-recipe-set`, on `feat/judge-proposals`. One change, one eval run, judged by the pooled keep-or-drop rule of step 141.

## The change

- `ExplanationPrompt.Simplify` gives each group in a *without a recipe* start's `at` a `"recipe": "none set"`, when the group has no recipe. The model now reads `"at":[{"building":"Smelter","recipe":"none set"}]` where it read `"at":[{"building":"Smelter"}]`. In step 137, *without a recipe* passed every check 3 of 3 and was wrong 3 of 3: it said the Iron Plate recipe was missing, not the Smelter's.
- **Test first:** `ExplanationTests.Says_a_start_without_a_recipe_has_no_recipe_set_where_it_is`. It failed before the change and passed after.

## Design

- **The module that owns it:** the Assistant's `Explaining/ExplanationPrompt`, which rewrites the trace for the model. Shortening `shortOf` (step 139) and writing `nextStep` and `way` happen there too. The MCP answer and the web app don't change.
- **Interface:** unchanged. `For` takes the same arguments. Only the facts it writes change, and the prompt's fingerprint with them.
- **Deletion test:** the new code is one branch inside `Simplify`, with no new type. Delete it and the model reads a start without a recipe as before. That is the behaviour the eval run measured, so the branch stays.

## The run

Qwen (`qwen2.5:7b`) on the GPU, every case, 3 repeats (`2026-11-29T11-11-10Z`), held to the previous committed run `2026-11-29T11-02-50Z` (step 139). It is committed and written as the baseline with `--baseline`.

- **The changed cases:** 1 of 19, *without a recipe*. It is the only case with a `noRecipe` start.

| Check | Pooled before | Pooled after |
|---|---|---|
| numbers | 100% | 100% |
| names | 100% | 100% |
| cause | 100% | 100% |
| panel | 100% | 100% |
| sentences | 67% | 100% |

- **Confirm run:** none needed, because no pooled rate fell.
- **Verdict:** *Keep: no check's pooled rate fell.*
- **Overall rates** (every case, against step 139's run): numbers 100%, names 91.23% (from 92.98%), cause 89.47% (from 84.21%), panel 100%, sentences 94.74% (from 96.49%). The other 18 cases read the same prompt as before, so these moves are sampling noise.
- **What the answers say now:** all three say "there is no recipe set for the Smelter". Before, all three said the Iron Plate recipe was missing.
- **For the owner:** the next step is still wrong in all three answers: "setting a recipe for Iron Plate production at the Smelter". The Smelter should make Iron Ingot, which is the start's `item`, but the facts don't say which recipe to set. The checks pass this. Proposal 7 (a `nextStep` for every start, such as "Set the Smelter's recipe to one that makes Iron Ingot.") would cover it.

## .NET points

| Here | In Java / Spring (or TypeScript) |
|---|---|
| **`JsonValue.TryGetValue`** tests the value's kind and reads it in one pattern: `properties["cause"] is JsonValue code && code.TryGetValue(out string? cause)`. `GetValue<string>()` throws if the value isn't a string. Primer: *`JsonValue.TryGetValue` over `GetValue`*. | Jackson's `node.path("cause").asText()`, which never throws. TypeScript: `typeof x.cause === "string"`. |
| **An implicit conversion into the tree:** `group["recipe"] = "none set"` turns the string into a `JsonValue`. | Jackson's `objectNode.put("recipe", "none set")`. |
| **`OfType<JsonObject>()`** keeps only the objects in a `JsonArray` of `JsonNode?`, typed, with nulls dropped. | `stream().filter(ObjectNode.class::isInstance).map(ObjectNode.class::cast)`. |

## Choices to overrule

- **The change is keyed on the API's cause code, `noRecipe`,** not on the term *without a recipe*: the term is the MCP server's to word (`TraceCauses`), while the code is the API's contract.
- **Only a group that has no recipe gets one:** a group the API ever gives a recipe keeps it.
- **"none set"** is the proposal's wording, as step 137 gave it.

**Test run:** `dotnet test SatisfactoryLedger.slnx` passed, 1490 of 1490 (Docker running), with the guardrails checking the new run.
