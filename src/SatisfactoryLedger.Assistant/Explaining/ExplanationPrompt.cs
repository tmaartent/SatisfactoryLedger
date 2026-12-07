using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.AI;

using SatisfactoryLedger.Assistant.LedgerTools;

namespace SatisfactoryLedger.Assistant.Explaining;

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

    private const string NoRecipeCause = "noRecipe";

    private const string NoRecipeSetAtItsMachines = "none set";

    private static readonly JsonSerializerOptions ApostrophesAsWrittenNotForHtml = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string FingerprintOf(IEnumerable<IEnumerable<ChatMessage>> prompts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (ChatMessage message in prompts.SelectMany(prompt => prompt))
        {
            hash.AppendData(Encoding.UTF8.GetBytes($"{message.Role}\n{message.Text.ReplaceLineEndings("\n")}\0"));
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    public static IReadOnlyList<ChatMessage> For(HeldBack limit, ToolCall facts, int start)
    {
        string held = limit == HeldBack.Starved ? "starved" : "output blocked";
        string others = facts.Answer.GetProperty("starts").GetArrayLength() > 1
            ? "\nThe ledger finds this starts in more than one place. These facts are one of several places; the others are explained beside it.\n"
            : "";
        string question = $"""
            Why are the {MachinesAskedAbout(facts.Answer)} machines {held}?
            {others}
            The facts, from {facts.Tool}:
            {ForTheModel(facts.Answer, start)}
            """;
        return [new ChatMessage(ChatRole.System, $"{Rules}\n{facts.Description}"), new ChatMessage(ChatRole.User, question)];
    }

    private static string ForTheModel(JsonElement answer, int start)
    {
        JsonNode node = JsonNode.Parse(answer.GetRawText())!;
        JsonNode? only = node["starts"]![start];
        node["starts"] = new JsonArray(only!.DeepClone());
        Simplify(node);

        return node.ToJsonString(ApostrophesAsWrittenNotForHtml);
    }

    private static void Simplify(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject properties:
                properties.Remove("ids");
                properties.Remove("positionMetres");

                properties.Remove("others");

                if (properties["path"] is JsonArray path)
                {
                    properties.Remove("path");
                    if (path.Count > 0)
                    {
                        properties["way"] = PathAsASentence(path);
                    }
                }

                if (properties["moreCapacity"] is JsonObject more)
                {
                    properties.Remove("moreCapacity");
                    properties["nextStep"] = NextStep(more, properties["at"]?[0]?["building"]?.GetValue<string>());
                }

                if (properties["shortOf"] is JsonObject lacks)
                {
                    properties["shortOf"] = new JsonArray([.. lacks.Select(lack => JsonValue.Create(lack.Key))]);
                }

                if (properties["cause"] is JsonValue code && code.TryGetValue(out string? cause) && cause == NoRecipeCause
                    && properties["at"] is JsonArray unset)
                {
                    foreach (JsonObject group in unset.OfType<JsonObject>().Where(group => group["recipe"] is null))
                    {
                        group["recipe"] = NoRecipeSetAtItsMachines;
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

    private static string NextStep(JsonObject more, string? bottleneck)
    {
        string tier = more["tier"]!.GetValue<string>();
        int lines = more["lines"]!.GetValue<int>();
        return lines == 1 ? $"Rebuild it as {tier}."
            : tier != bottleneck ? $"Rebuild it as lines of {tier} side by side."
            : lines == 2 ? $"Lay another {tier} beside it."
            : $"Lay more lines of {tier} beside it.";
    }

    private static string PathAsASentence(JsonArray path)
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

    private static string MachinesAskedAbout(JsonElement trace)
    {
        string building = trace.GetProperty("building").GetString()!;
        return trace.TryGetProperty("recipe", out JsonElement recipe) && recipe.ValueKind == JsonValueKind.String
            ? $"{building} ({recipe.GetString()})"
            : building;
    }
}
