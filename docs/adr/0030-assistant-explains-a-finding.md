# ADR-0030: The Assistant explains a finding, from the MCP server's tools, with a local model or Claude

- **Status:** Accepted
- **Date:** 2026-11-21

## Context
AI enhancement 3 ([ai-enhancements.md](../domain/ai-enhancements.md)): the findings are correct but terse. A button on a finding should explain it in a few sentences, with a next step, grounded in the finding's trace (BR-A20, BR-A21).

The enhancements doc planned an *Assistant module* in the API, using the other modules' `*.Contracts`. Since then, the MCP server (ADR-0029) already turns the API's answers into the player's language, and has the traces as tools. Four questions: where the Assistant runs, where its facts come from, which models it uses, and how a model stays with the facts.

## Decision
- **Its own service in the AppHost:** `SatisfactoryLedger.Assistant`, an ASP.NET Core app with `POST /api/v1/assistant/explanations` and `GET /api/v1/assistant/models`. The model and its latency stay out of the API's process. *(Decided 2026-11-21.)*
- **Its facts come from the MCP server, as an MCP client.** It calls `trace_upstream` for a starved finding and `trace_downstream` for an output-blocked one, and gives the model:
  - the tool's answer, without the machines' ids and positions, each cause by the ledger's term alone (the MCP server's `causeTerm`, from `TraceCauses`, the one place the terms are written; decided 2026-11-22);
  - the tool's own description, which says what every cause means.

  The names, positions and causes are then the same ones Claude Code sees. The Assistant references neither the API's records nor the MCP server's code.
- **Code chooses the tool; the model makes one call per start.** No agent loop: the finding says which trace fits. Tool-calling agents are for idea 6.
- **Every start is explained, each in a call of its own** (decided 2026-11-22, step 65). The model is given one start at a time and told there are others; code joins the answers as paragraphs, in the trace's order. *At first one call got all the starts and the rules asked for "the main cause". The model then picked one: of two Smelters that nothing brings Iron Ore to, and Iron Ingot taken by others, it named only the second. Asked for every start in one prompt, it merged them into "Iron Ore taken by others", which neither start says.*
- **Models behind `IChatClient`** (`Microsoft.Extensions.AI`), each registered under a key:
  - `local`: **Qwen 2.5 7B** (`qwen2.5:7b`, 4-bit, 4.7 GB) on **Ollama in a container** with the GPU, started by the AppHost (CommunityToolkit.Aspire). Always there. *(Container and local model decided 2026-11-21; the model is a default, to be overruled.)*
  - `claude`: Claude (`claude-sonnet-5-5`) through Anthropic's SDK, only when the AppHost has the secret `Parameters:anthropic-api-key`. *(Decided 2026-11-21.)*

  A request names the model; the first is the default. Step 2's evals can compare the two on the same facts.
- **Grounding rules in the prompt:**
  - use only the facts;
  - write names as the facts give them;
  - write no numbers: the panel gives them *(decided 2026-11-22, step 64; at first: copy numbers, never compute one)*;
  - say "in the model";
  - the start's cause in plain words, and one next step;
  - no list of the starts and no positions: the panel lists those. Nor who else takes an item: the model isn't given them *(step 65; it listed them all)*;
  - two or three sentences.

  Temperature 0.2.
- **The model gets no numbers and writes none** (decided 2026-11-22, step 64). Code removes every number from the answer before the model sees it, and a bottleneck's next step is worded without its count of lines. The panel's list gives the numbers, each with its label. Numbers in names stay (Conveyor Belt Mk.6). *At first the model copied numbers from the facts and code checked that each came from them. Qwen 2.5 7B copied them right but pinned them on the wrong things: "only 9 units of Wire per minute" for 9 starved Assemblers on a belt full at 1,200/min. A check of values can't catch that.*
- **Code checks for numbers.** A number in the answer outside the names the facts give is returned in `unsupportedNumbers`, and the panel flags it, pointing at the list. This is "the model explains, the solver computes", checked rather than hoped for.
- **When nothing is held back,** the trace's own note is the answer, without a model.
- **The answer shows its sources:** the model and the tool. Beside the text, the panel lists *where it starts*: built by code from the tool's answer, not by the model, with one row per cause and item and each place linked to the map (`?focus=` its first id). The model says why; the list says where. *(Decided 2026-11-21, instead of the raw JSON.)*
- **The explanation stays beside every page** (decided 2026-11-22): the Explanation tab of the sidebar on the right of every World page, not a dialog. Following its links to the map or a 3D view keeps it. One at a time, a new question replaces it; asking shows the tab, opening the sidebar if it was collapsed. It's cleared when the player moves to another snapshot; with nothing asked, the tab says where to ask. *(First a panel of its own, the same day; it became a tab when the sidebar took the pages' side panels, step 63.)*
- **Where to ask:** *Explain why* in the findings table and beside a machine clicked in 3D, and a click on a starved or output-blocked machine of no factory on the map. A machine of a factory opens the factory's page instead, which asks from its 3D view. *(Decided 2026-11-22.)*

## Alternatives considered
- **An Assistant module in the API** (the enhancements doc's plan): no extra process, but the chat clients, their timeouts and a model's latency would live in the API. The name translation would also need writing a second time.
- **A shared library with the MCP server's API client and Catalog names:** the Assistant would call the API directly. That's one hop fewer, but it couples two apps through code instead of through a protocol. It would also skip what this step shows, the MCP server used by a client other than Claude Code.
- **Letting the model choose the tools** (`FunctionInvokingChatClient` with the MCP tools as `AIFunction`s): needed when the question is open, not when the finding already says which trace fits. Small local models are also least reliable at tool calling.
- **A native Ollama install:** a simpler GPU setup, but outside the AppHost and its dashboard.

## Consequences
- **The first run downloads the model** (about 4.7 GB) into a data volume; the Assistant waits for it, while the web app doesn't. The model then stays loaded in the GPU's 8 GB.
- **Ollama's context is set to 16k tokens** (`OLLAMA_CONTEXT_LENGTH`). Its default below 24 GB of VRAM is 4k, and Ollama cuts a longer prompt from the start, so the model loses the rules and the cause definitions without an error. A trace of a large factory was 4855 tokens; its ids took most of them, hence leaving them out.
- **The Assistant needs the MCP server, which needs the API.** One more hop per explanation, all local.
- **No retries for the model's HTTP client:** ServiceDefaults gives every client retries and a 10-second attempt timeout. A model's first answer takes longer while the model loads, and a retry would ask it all again. Removing them for one client needs `RemoveAllResilienceHandlers`, experimental in 10.10 (EXTEXP0001).
- **The dashboard shows the prompts** in development: `Experimental.Microsoft.Extensions.AI` is traced, with sensitive data on.
- **The web app calls the Assistant by hand,** not through the generated client: `api/openapi.json` is the API's contract. The proxy of the web app's server sends `/api/v1/assistant` to the Assistant.
- **Explanations aren't stored or cached:** each click asks the model again. Storing them is for the evals.
- **An explanation covers one building and recipe at a time,** like the trace it stands on.
