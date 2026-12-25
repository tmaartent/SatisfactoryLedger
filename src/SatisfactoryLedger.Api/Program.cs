using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

using SatisfactoryLedger.Catalog;
using SatisfactoryLedger.World;

using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.OpenApi;

using Scalar.AspNetCore;

using Wolverine;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddCatalogModule();
builder.AddWorldModule();

builder.Services.AddProblemDetails();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    foreach (OpenApiSchema schema in document.Components?.Schemas?.Values.OfType<OpenApiSchema>() ?? [])
    {
        schema.Enum = schema.Enum?.Where(value => value is not null).ToList();
    }

    return Task.CompletedTask;
}));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

const string buildTimeOpenApiGenerator = "GetDocument.Insider";
bool generatingOpenApiWithoutDatabaseOrRabbitMq = Assembly.GetEntryAssembly()?.GetName().Name == buildTimeOpenApiGenerator;
if (!generatingOpenApiWithoutDatabaseOrRabbitMq)
{
    builder.UseWolverine(options => options.AddWorldMessaging());
}

var app = builder.Build();

app.UseResponseCompression();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception is BadHttpRequestException clientMistakeThrownInDevelopment
        ? clientMistakeThrownInDevelopment.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    await app.Services.MigrateCatalogDatabaseAsync();
    await app.Services.MigrateWorldDatabaseAsync();
}

app.UseHttpsRedirection();

app.MapCatalogEndpoints();
app.MapWorldEndpoints();

await app.RunAsync();