using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.LedgerTools;

namespace SatisfactoryLedger.Assistant.Explaining;

/// <summary>
/// What a model is told to explain a finding: rules that keep it to the facts, the tool's own description of what its
/// answer means, and the answer itself. Grounding, not knowledge: the model may not know the game, and needn't.
/// </summary>
internal static class ExplanationPrompt
{
    private const string Rules = """
        You explain one finding of the Satisfactory Ledger to the player whose factory it is. The ledger analyses a
        snapshot of their world in a model of it. You get the facts from one of the ledger's tools, as JSON.

        Rules:
        - Use only these facts. Don't add what you know or guess about the game.
        - Write buildings, recipes and items exactly as the facts name them, e.g. "Quantum Encoder (Superposition Oscillator)".
        - Write no numbers: no counts, rates or percentages. The player sees the ledger's numbers beside your text.
          Say in words what is short, full or left over, and where.
        - The facts give one start. Say its cause in the ledger's term the facts give it ("taken by others") and the
          item it concerns, then one next step the player can take. Never write the tool's names for the causes.
        - A start with a nextStep: that is the next step for it. Give it as written, and suggest no other belt, lift or pipe.
        - Each start's way says what the machines asked about lack (or can't get away) and how that leads to the start.
          Name what they lack first, as the way does; don't skip to the start's item.
        - The player sees every start beside your text, as a list with links to the map: don't list the starts, and
          don't give positions.
        - The facts are the ledger's model of the world: say "in the model" or "the ledger finds", not that it is certain.
        - Two or three sentences of plain text: no headings, lists or Markdown.

        The tool's own description of what it answers:
        """;

    /// <summary>
    /// The fingerprint of what a model reads (ADR-0035): a hash of every message of the prompts given, each with its role,
    /// so the rules, the question, the tool's description and the facts as rewritten here all count. An eval run records
    /// it for its cases' prompts; the eval's guardrail fails when the newest run has another, so a change to any of them,
    /// or to a trace, can't be merged unevaluated.
    /// </summary>
    public static string FingerprintOf(IEnumerable<IEnumerable<ChatMessage>> prompts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (ChatMessage message in prompts.SelectMany(prompt => prompt))
        {
            // A NUL between messages, so where one ends can't be moved without changing the hash.
            hash.AppendData(Encoding.UTF8.GetBytes($"{message.Role}\n{message.Text.ReplaceLineEndings("\n")}\0"));
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    /// <summary>
    /// The question about one of the trace's starts. With two starts in one prompt, a small model merged them into one
    /// cause that neither gives: "Iron Ore taken by others" from "nothing brings Iron Ore" and "Iron Ingot taken by
    /// others" (asked 2026-11-22). So each start is asked about on its own.
    /// </summary>
    public static IReadOnlyList<ChatMessage> For(HeldBack limit, ToolCall facts, int start)
    {
        string held = limit == HeldBack.Starved ? "starved" : "output blocked";
        string others = facts.Answer.GetProperty("starts").GetArrayLength() > 1
            ? "\nThe ledger finds this starts in more than one place. These facts are one of several places; the others are explained beside it.\n"
            : "";
        string question = $"""
            Why are the {Kind(facts.Answer)} machines {held}?
            {others}
            The facts, from {facts.Tool}:
            {ForTheModel(facts.Answer, start)}
            """;
        return [new ChatMessage(ChatRole.System, $"{Rules}\n{facts.Description}"), new ChatMessage(ChatRole.User, question)];
    }

    /// <summary>
    /// The answer without its numbers, the machines' ids and positions, and who else takes an item. The panel gives the
    /// numbers: a small model copied them right but pinned them on the wrong things (asked 2026-11-22). It also names
    /// who else takes an item, which a model listed in full. The panel links the ids and positions to the map, and they
    /// take most of a large trace's tokens. A prompt longer than the model's context loses its start, the rules.
    /// Each cause is the ledger's term alone (the MCP server's causeTerm), so the model doesn't repeat the code for it.
    /// A bottleneck's more capacity is a sentence, its nextStep: given the tier, lines and rate, a small model took the
    /// rate for the belt's capacity and the lines for how many there are now. The panel shows the lines and the rate.
    /// A start's path is a sentence too, its way: given the steps, a small model skipped from the machines asked about
    /// to the start's item. A starved consumer's shortOf keeps the names of what it lacks, without their shares.
    /// A start without a recipe says at its machines that they have none set: told the cause alone, a small model said
    /// the Iron Plate recipe was missing, not the Smelter's (step 137, 3 of 3). Every other start gets a nextStep from its
    /// cause, its item and its building: without one, a small model's step chased a cause the facts don't give (step 137).
    /// </summary>
    private static string ForTheModel(JsonElement answer, int start)
    {
        JsonNode node = JsonNode.Parse(answer.GetRawText())!;
        JsonNode? only = node["starts"]![start];
        node["starts"] = new JsonArray(only!.DeepClone());
        Simplify(node);

        // Not for HTML: "can't" stays as written, not ', for the model to read and copy.
        return node.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    private static void Simplify(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject properties:
                properties.Remove("ids");
                properties.Remove("positionMetres");

                // Who else takes it: the panel names them, and a model given them lists them all.
                properties.Remove("others");

                if (properties["path"] is JsonArray path)
                {
                    properties.Remove("path");
                    if (path.Count > 0)
                    {
                        properties["way"] = Way(path);
                    }
                }

                if (properties["moreCapacity"] is JsonObject more)
                {
                    properties.Remove("moreCapacity");
                    properties["nextStep"] = NextStep(more, properties["at"]?[0]?["building"]?.GetValue<string>());
                }

                // Every other start's next step, from its cause: a bottleneck's is what it needs, above.
                if (properties["nextStep"] is null && properties["cause"] is JsonValue causeCode
                    && causeCode.TryGetValue(out string? causeOfStart)
                    && properties["item"] is JsonValue itemName && itemName.TryGetValue(out string? startItem)
                    && properties["at"] is JsonArray { Count: > 0 } groups
                    && groups[0]?["building"] is JsonValue at && at.TryGetValue(out string? building)
                    && NextStepFrom(causeOfStart, startItem, building) is { } step)
                {
                    properties["nextStep"] = step;
                }

                // What a starved consumer lacks, by name: its shares are numbers, and dropping them left it empty.
                if (properties["shortOf"] is JsonObject lacks)
                {
                    properties["shortOf"] = new JsonArray([.. lacks.Select(lack => JsonValue.Create(lack.Key))]);
                }

                // Which recipe is missing: the start's own machines have none set.
                if (properties["cause"] is JsonValue code && code.TryGetValue(out string? cause) && cause == "noRecipe"
                    && properties["at"] is JsonArray unset)
                {
                    foreach (JsonObject group in unset.OfType<JsonObject>().Where(group => group["recipe"] is null))
                    {
                        group["recipe"] = "none set";
                    }
                }

                if (properties["causeTerm"] is JsonValue term && term.TryGetValue(out string? words))
                {
                    properties.Remove("causeTerm");
                    properties["cause"] = words;
                }

                foreach (string number in properties.Where(property => property.Value?.GetValueKind() == JsonValueKind.Number).Select(property => property.Key).ToList())
                {
                    properties.Remove(number);
                }

                foreach (KeyValuePair<string, JsonNode?> property in properties)
                {
                    Simplify(property.Value);
                }

                break;
            case JsonArray items:
                foreach (JsonNode? item in items)
                {
                    Simplify(item);
                }

                break;
        }
    }

    /// <summary>
    /// What a bottleneck needs, as the step to take, in words: how many lines is the panel's. Another line beside it when
    /// it's of the tier needed already, otherwise a rebuild as the tier, in lines side by side when one isn't enough.
    /// </summary>
    private static string NextStep(JsonObject more, string? bottleneck)
    {
        string tier = more["tier"]!.GetValue<string>();
        int lines = more["lines"]!.GetValue<int>();
        return lines == 1 ? $"Rebuild it as {tier}."
            : tier != bottleneck ? $"Rebuild it as lines of {tier} side by side."
            : lines == 2 ? $"Lay another {tier} beside it."
            : $"Lay more lines of {tier} beside it.";
    }

    /// <summary>
    /// A start's next step, written from its cause (the API's code) for its item and the building where it starts: one
    /// plain sentence that doesn't word the cause again, so the model keeps the cause's term (steps 143 to 146). A
    /// bottleneck's is what it needs (<see cref="NextStep"/>); a cause without a sentence here gets none.
    /// </summary>
    private static string? NextStepFrom(string cause, string item, string building) => cause switch
    {
        "tooFewProducers" => $"Build more {building} machines that make {item}.",
        "sourceAtLimit" => $"Upgrade the {building}, or build another one for {item}.",
        "takenByOthers" => $"Build another {building} that makes {item}, for the machines asked about alone.",
        "nothingBringsIt" => $"Connect a producer of {item} to the {building}.",
        "noRecipe" => $"Set the {building}'s recipe to one that makes {item}.",
        "unknownSupply" => $"Check that enough {item} reaches the {building}.",
        "producerOutputBlocked" => $"Give every output of the {building} machines a way out, so they keep making {item}.",
        "unclear" => $"Look at the {building} in the game to see what holds back the {item}.",
        "tooFewConsumers" => $"Build more {building} machines that take {item}.",
        "suppliedByOthers" => $"Send the {building} machines less {item} from other producers.",
        "consumerStarved" => $"Bring the {building} machines more of their other inputs, so they take more {item}.",
        "storageFull" => $"Empty the {building}, or build a line that takes the {item} on from it.",
        "nowhereToGo" => $"Connect the {building} to a machine that takes {item}.",
        "noDroneRefuels" => $"Send a drone to refuel at the {building}, or take the {item} out of its fuel slot.",
        _ => null,
    };

    /// <summary>
    /// The path to a start as a sentence: "The Assembler (Nobelisk) machines are short of Black Powder, made by the
    /// Assembler (Black Powder) machines, which are short of Sulfur." Downstream: what they can't get away, and to whom.
    /// The path lists a step's machines one kind at a time, each with the step's item.
    /// </summary>
    private static string Way(JsonArray path)
    {
        List<(string Item, List<string> Machines)> steps = [];
        bool upstream = path[0]?["shortOf"] is not null;
        foreach (JsonNode? step in path)
        {
            string item = (step?["shortOf"] ?? step?["cannotLeave"])?.GetValue<string>() ?? "";
            string building = step?["building"]?.GetValue<string>() ?? "";
            string machines = step?["recipe"]?.GetValue<string>() is { } recipe ? $"{building} ({recipe})" : building;
            if (steps.Count > 0 && steps[^1].Item == item)
            {
                steps[^1].Machines.Add(machines);
            }
            else
            {
                steps.Add((item, [machines]));
            }
        }

        string Held(string item) => upstream ? $"are short of {item}" : $"can't get {item} away";
        string way = $"The {string.Join(" and ", steps[0].Machines)} machines {Held(steps[0].Item)}";
        foreach ((string item, List<string> machines) in steps.Skip(1))
        {
            way += $"{(upstream ? ", made by" : ", to")} the {string.Join(" and ", machines)} machines, which {Held(item)}";
        }

        return way + ".";
    }

    /// <summary>The machines asked about as the trace names them: "Constructor (Iron Plate)".</summary>
    private static string Kind(JsonElement trace)
    {
        string building = trace.GetProperty("building").GetString()!;
        return trace.TryGetProperty("recipe", out JsonElement recipe) && recipe.ValueKind == JsonValueKind.String
            ? $"{building} ({recipe.GetString()})"
            : building;
    }
}
