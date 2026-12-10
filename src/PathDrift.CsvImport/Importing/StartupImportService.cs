using Microsoft.Extensions.Options;

using PathDrift.CsvImport.Resilience;

namespace PathDrift.CsvImport.Importing;

/// <summary>
/// Imports the data directory once at startup, retrying while the receiver is unavailable,
/// so the two services can be started in any order.
/// </summary>
public sealed class StartupImportService(
    IServiceScopeFactory scopeFactory,
    UnavailableRetryPolicy retryPolicy,
    IOptions<ImportOptions> options,
    ILogger<StartupImportService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await retryPolicy.ExecuteAsync(
                async cancellationToken =>
                {
                    // A fresh scope per attempt: this service lives for the whole app, but the
                    // gRPC client is short-lived by design, so holding one forever would make it
                    // a captive dependency.
                    using var scope = scopeFactory.CreateScope();
                    var importer = scope.ServiceProvider.GetRequiredService<PathImporter>();
                    await importer.ImportAllAsync(cancellationToken);
                },
                options.Value.MaxAttempts,
                options.Value.InitialRetryDelay,
                stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Logged rather than rethrown: an unhandled exception here would stop the whole
            // app, and POST /import can still be used once the problem is fixed.
            logger.LogError(ex, "Startup import failed. Use POST /import to retry.");
        }
    }
}
