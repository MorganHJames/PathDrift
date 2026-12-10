using Grpc.Core;

using Microsoft.Extensions.Options;

using PathDrift.Contracts.V1;
using PathDrift.CsvImport.Importing;
using PathDrift.CsvImport.Parsing;
using PathDrift.CsvImport.Resilience;

var builder = WebApplication.CreateBuilder(args);

// Typed, validated settings: a missing or malformed value stops the app at startup
// with a clear message, rather than failing on the first import.
builder.Services.AddOptions<ReceiverOptions>()
    .Bind(builder.Configuration.GetSection(ReceiverOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<ImportOptions>()
    .Bind(builder.Configuration.GetSection(ImportOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Registered once so the underlying HTTP/2 connection is reused across imports,
// instead of opening a new channel per request.
builder.Services.AddGrpcClient<PathIngest.PathIngestClient>((services, options) =>
{
    options.Address = new Uri(services.GetRequiredService<IOptions<ReceiverOptions>>().Value.Address);
});

builder.Services.AddSingleton<PathDriftCsvParser>();
builder.Services.AddTransient<PathImporter>();
builder.Services.AddSingleton<UnavailableRetryPolicy>();
builder.Services.AddHostedService<StartupImportService>();

var app = builder.Build();

app.MapGet("/", () => "CSV import service. POST /import to re-import the data folder.");

app.MapPost("/import", async (PathImporter importer, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await importer.ImportAllAsync(cancellationToken));
    }
    // Clear, specific statuses rather than a bare 500, so the caller knows what went wrong.
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
    {
        return Results.Problem(
            $"The receiver is unavailable: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.DeadlineExceeded)
    {
        return Results.Problem(
            "The receiver did not respond in time.",
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (DirectoryNotFoundException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();
