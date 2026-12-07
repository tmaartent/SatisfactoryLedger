const string contextTokensForALargeTrace = "16384";
const string npmPassesTheRestToTheScript = "--";
const string everyNetworkThePcIsOn = "0.0.0.0";

var builder = DistributedApplication.CreateBuilder(args);

var ledger = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("ledger");

var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin();

var api = builder.AddProject<Projects.SatisfactoryLedger_Api>("api")
    .WithReference(ledger)
    .WithReference(rabbitmq)
    .WaitFor(ledger)
    .WaitFor(rabbitmq);

builder.AddProject<Projects.SatisfactoryLedger_AnalysisService>("analysis")
    .WithReference(rabbitmq)
    .WithReference(api)
    .WaitFor(rabbitmq)
    .WaitFor(api);

var mcp = builder.AddProject<Projects.SatisfactoryLedger_Mcp>("mcp")
    .WithReference(api)
    .WaitFor(api);

var chat = builder.AddOllama("ollama")
    .WithDataVolume()
    .WithGPUSupport()
    .WithEnvironment("OLLAMA_CONTEXT_LENGTH", contextTokensForALargeTrace)
    .AddModel("chat", "qwen2.5:7b");

var assistant = builder.AddProject<Projects.SatisfactoryLedger_Assistant>("assistant")
    .WithReference(mcp)
    .WithReference(chat)
    .WaitFor(mcp)
    .WaitFor(chat);

if (!string.IsNullOrEmpty(builder.Configuration["Parameters:anthropic-api-key"]))
{
    var anthropicApiKey = builder.AddParameter("anthropic-api-key", secret: true);
    assistant.WithEnvironment("Anthropic__ApiKey", anthropicApiKey);
}

builder.AddJavaScriptApp("web", "../../web", "start")
    .WithRunScript("start", [npmPassesTheRestToTheScript, "--host", everyNetworkThePcIsOn])
    .WithReference(api)
    .WithReference(assistant)
    .WaitFor(api)
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
