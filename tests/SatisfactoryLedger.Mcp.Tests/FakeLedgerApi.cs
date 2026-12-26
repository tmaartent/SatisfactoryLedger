using System.Net;
using System.Text;
using System.Text.Json;

namespace SatisfactoryLedger.Mcp.Tests;

internal sealed class FakeLedgerApi
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Json)> _answers = new(StringComparer.Ordinal);

    public List<string> Asked { get; } = [];

    public FakeLedgerApi Answer(string pathAndQuery, object body, HttpStatusCode status = HttpStatusCode.OK)
    {
        string json = JsonSerializer.Serialize(body, JsonSerializerOptions.Web);
        string? misfit = ApiDescription.Misfit(pathAndQuery, status, json);
        if (misfit is not null)
        {
            throw new InvalidOperationException(misfit);
        }

        _answers[pathAndQuery] = (status, json);
        return this;
    }

    public HttpMessageHandler NewHandler() => new AnsweringHandler(this);

    private HttpResponseMessage Respond(HttpRequestMessage request)
    {
        string asked = request.RequestUri!.PathAndQuery;
        Asked.Add(asked);
        return _answers.TryGetValue(asked, out var answer)
            ? new HttpResponseMessage(answer.Status) { Content = new StringContent(answer.Json, Encoding.UTF8, ApiDescription.MediaTypeOf(answer.Status)) }
            : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private sealed class AnsweringHandler(FakeLedgerApi api) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(api.Respond(request));
    }
}
