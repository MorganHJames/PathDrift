using Grpc.Core;
using Grpc.Core.Testing;
using PathDrift.Protocol;
using PathDriftBlazor.Services;

namespace PathDrift.Tests;

// Example of testing a gRPC service handler directly, without starting a server.
[TestClass]
public class PingServiceTests
{
    [TestMethod]
    public async Task Ping_ReturnsReply()
    {
        var service = new PingService();
        var context = TestServerCallContext.Create(
            method: "Ping",
            host: "localhost",
            deadline: DateTime.UtcNow.AddMinutes(1),
            requestHeaders: [],
            cancellationToken: CancellationToken.None,
            peer: "127.0.0.1",
            authContext: null,
            contextPropagationToken: null,
            writeHeadersFunc: _ => Task.CompletedTask,
            writeOptionsGetter: () => new WriteOptions(),
            writeOptionsSetter: _ => { });

        var reply = await service.Ping(new PingRequest(), context);

        Assert.IsNotNull(reply);
    }
}
