using Grpc.Net.Client;
using PathDrift.Protocol;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "CSV import service.");

// Placeholder wiring to prove the two services can talk to each other.
app.MapGet("/ping", async (IConfiguration configuration, CancellationToken cancellationToken) =>
{
    using var channel = GrpcChannel.ForAddress(configuration["UiServiceAddress"]!);
    var client = new Ping.PingClient(channel);
    await client.PingAsync(new PingRequest(), cancellationToken: cancellationToken);
    return Results.Ok("Pong");
});

app.Run();
