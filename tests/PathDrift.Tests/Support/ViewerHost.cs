using Grpc.Net.Client;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using PathDrift.Contracts.V1;
using PathDrift.Viewer.Services;

namespace PathDrift.Tests.Support;

/// <summary>
/// Runs the real viewer service in memory and gives tests a real gRPC client connected to it,
/// so tests exercise the actual contract, routing and serialisation rather than a fake.
/// </summary>
internal sealed class ViewerHost : IDisposable
{
    // Any type from the viewer's assembly identifies the app to host. Program would be
    // ambiguous here because the test project references both services.
    private readonly WebApplicationFactory<PathIngestService> _factory = new();
    private readonly GrpcChannel _channel;

    public ViewerHost()
    {
        _channel = GrpcChannel.ForAddress(_factory.Server.BaseAddress, new GrpcChannelOptions
        {
            HttpHandler = _factory.Server.CreateHandler(),
        });
        Client = new PathIngest.PathIngestClient(_channel);
    }

    public PathIngest.PathIngestClient Client { get; }

    public IPathStore Store => _factory.Services.GetRequiredService<IPathStore>();

    public void Dispose()
    {
        _channel.Dispose();
        _factory.Dispose();
    }
}
