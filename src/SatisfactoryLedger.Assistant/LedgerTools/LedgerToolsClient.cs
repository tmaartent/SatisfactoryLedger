using System.Text.Json;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace SatisfactoryLedger.Assistant.LedgerTools;

internal sealed class LedgerToolsClient(HttpClient http, ILoggerFactory loggerFactory)
{
    public async Task<ToolCall> CallAsync(string tool, IReadOnlyDictionary<string, object?> arguments, CancellationToken cancellationToken)
    {
        var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(http.BaseAddress!, "/mcp") }, http, loggerFactory);
        await using McpClient client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory, cancellationToken: cancellationToken);

        IList<McpClientTool> tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
        McpClientTool described = tools.FirstOrDefault(listed => listed.Name == tool)
            ?? throw new LedgerToolException($"The ledger's MCP server has no tool {tool}.");

        CallToolResult result = await client.CallToolAsync(tool, arguments, cancellationToken: cancellationToken);
        string text = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        return result.IsError == true
            ? throw new LedgerToolException(text)
            : new ToolCall(tool, described.Description, arguments, JsonDocument.Parse(text).RootElement.Clone());
    }
}
