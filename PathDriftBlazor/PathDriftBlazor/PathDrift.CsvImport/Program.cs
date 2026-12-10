using Grpc.Net.Client;
using PathDrift.Contracts.V1;
using PathDrift.Protocol;

var builder = WebApplication.CreateBuilder(args);

// Fail at startup with a clear message rather than on the first request.
var uiServiceAddress = builder.Configuration["UiServiceAddress"]
    ?? throw new InvalidOperationException("Configuration value 'UiServiceAddress' is missing.");

// Registered once so the underlying HTTP/2 connection is reused across imports,
// instead of opening a new channel per request.
builder.Services.AddGrpcClient<PathIngest.PathIngestClient>(options =>
{
    options.Address = new Uri(uiServiceAddress);
});

var app = builder.Build();

app.MapGet("/", () => "CSV import service.");

// Walking skeleton: sends one hard-coded point to prove the gRPC pipe works end to end.
// Replaced by the real CSV import in a later step.
app.MapPost("/import", async (PathIngest.PathIngestClient client, CancellationToken cancellationToken) =>
{
    using var call = client.SendPoints(cancellationToken: cancellationToken);

    await call.RequestStream.WriteAsync(new PathPoint
    {
        PathId = "Path_2",
        Index = 0,
        Position = new Vector3 { X = -308.3428217, Y = -104.3258526, Z = 614.7202431 },
        Rotation = new Vector3 { X = 1.470218752, Y = 2.290488904, Z = -91.87757768 },
    });

    // Tells the receiver no more points are coming, so its read loop can finish and reply.
    await call.RequestStream.CompleteAsync();
    var reply = await call;

    return Results.Ok($"Sent 1 point; receiver confirmed {reply.PointsReceived}.");
});

// Template placeholder, removed in the tidy-up commit.
app.MapGet("/ping", async (IConfiguration configuration, CancellationToken cancellationToken) =>
{
    using var channel = GrpcChannel.ForAddress(configuration["UiServiceAddress"]!);
    var client = new Ping.PingClient(channel);
    await client.PingAsync(new PingRequest(), cancellationToken: cancellationToken);
    return Results.Ok("Pong");
});

app.Run();
