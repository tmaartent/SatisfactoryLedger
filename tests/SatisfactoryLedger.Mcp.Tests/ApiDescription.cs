using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Json.Schema;

namespace SatisfactoryLedger.Mcp.Tests;

internal static class ApiDescription
{
    private static readonly JsonObject Document =
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "openapi.json")))!.AsObject();

    public static string? Misfit(string pathAndQuery, HttpStatusCode status, string json)
    {
        string path = pathAndQuery.Split('?')[0];
        var operation = Document["paths"]!.AsObject()
            .Where(entry => Regex.IsMatch(path, "^" + Regex.Replace(entry.Key, "{[^}]+}", "[^/]+") + "$"))
            .Select(entry => entry.Value?["get"])
            .FirstOrDefault(get => get is not null);
        if (operation is null)
        {
            return $"The API has no GET {path}.";
        }

        JsonNode? schema = operation["responses"]?[((int)status).ToString(CultureInfo.InvariantCulture)]?["content"]?[MediaTypeOf(status)]?["schema"];
        if (schema is null)
        {
            return $"GET {path} doesn't answer {(int)status} with {MediaTypeOf(status)}.";
        }

        JsonObject whole = schema.DeepClone() as JsonObject ?? [];
        whole["$schema"] = "https://json-schema.org/draft/2020-12/schema";
        whole["components"] = Document["components"]!.DeepClone();
        JsonSchema check = JsonSchema.Build(
            JsonSerializer.SerializeToElement(whole),
            new BuildOptions { SchemaRegistry = new SchemaRegistry() },
            new Uri($"https://api.test/{Guid.NewGuid()}"));

        EvaluationResults results = check.Evaluate(
            JsonDocument.Parse(json).RootElement,
            new EvaluationOptions { OutputFormat = OutputFormat.Hierarchical });
        return results.IsValid
            ? null
            : $"GET {pathAndQuery} answering {(int)status} doesn't fit the API: " + string.Join("; ", Errors(results).Distinct().Take(10));
    }

    public static string MediaTypeOf(HttpStatusCode status) => (int)status >= 400 ? "application/problem+json" : "application/json";

    private static IEnumerable<string> Errors(EvaluationResults results)
    {
        if (results.IsValid)
        {
            return [];
        }

        IEnumerable<string> own = (results.Errors ?? new Dictionary<string, string>())
            .Select(error => $"{results.InstanceLocation} {error.Value}");
        return own.Concat((results.Details ?? []).SelectMany(Errors));
    }
}
