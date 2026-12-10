using Grpc.Core;
using PathDrift.Contracts.V1;
using PathDrift.CsvImport.Importing;
using PathDrift.CsvImport.Parsing;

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

builder.Services.AddOptions<ImportOptions>()
    .Bind(builder.Configuration.GetSection(ImportOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<PathDriftCsvParser>();
builder.Services.AddTransient<PathImporter>();
builder.Services.AddHostedService<StartupImportService>();

var app = builder.Build();

app.MapGet("/", () => "CSV import service. POST /import to re-import the data folder.");

app.MapPost("/import", async (PathImporter importer, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await importer.ImportAllAsync(cancellationToken));
    }
    catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
    {
        // A clear 503 rather than a bare 500, so the caller knows to try again later.
        return Results.Problem(
            $"The receiver is unavailable: {ex.Status.Detail}",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (DirectoryNotFoundException ex)
    {
        return Results.Problem(ex.Message, statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();
