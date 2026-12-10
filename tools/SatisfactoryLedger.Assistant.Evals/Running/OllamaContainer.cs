using Docker.DotNet.Models;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

using Microsoft.Extensions.AI;

using OllamaSharp;
using OllamaSharp.Models;

namespace SatisfactoryLedger.Assistant.Evals.Running;

internal sealed class OllamaContainer : IAsyncDisposable
{
    private const string AppHostImage = "ollama/ollama:0.34.4";

    private const int Port = 11434;

    private readonly IContainer _container;

    private OllamaContainer(IContainer container) => _container = container;

    public Uri Endpoint => new($"http://{_container.Hostname}:{_container.GetMappedPublicPort(Port)}");

    public static async Task<OllamaContainer> StartAsync(string volume, CancellationToken cancellationToken)
    {
        IContainer container = new ContainerBuilder(AppHostImage)
            .WithPortBinding(Port, assignRandomHostPort: true)
            .WithVolumeMount(volume, "/root/.ollama")
            .WithEnvironment("OLLAMA_CONTEXT_LENGTH", "16384")
            .WithCreateParameterModifier(WithAllGpus)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(Port).ForPath("/api/tags")))
            .Build();
        await container.StartAsync(cancellationToken);
        return new OllamaContainer(container);
    }

    public async Task<IChatClient> ModelAsync(string model, CancellationToken cancellationToken)
    {
        var ollama = new OllamaApiClient(new HttpClient { BaseAddress = Endpoint, Timeout = TimeSpan.FromMinutes(10) }, model);
        IEnumerable<Model> models = await ollama.ListLocalModelsAsync(cancellationToken);
        if (!models.Any(local => local.Name == model))
        {
            Console.WriteLine($"The volume has no {model}: pulling it (some 4.7 GB for qwen2.5:7b).");
            await foreach (PullModelResponse? _ in ollama.PullModelAsync(model, cancellationToken))
            {
            }
        }

        return ollama;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    private static void WithAllGpus(CreateContainerParameters parameters) =>
        (parameters.HostConfig ??= new HostConfig()).DeviceRequests = [new DeviceRequest { Driver = "nvidia", Count = -1, Capabilities = [["gpu"]] }];
}
