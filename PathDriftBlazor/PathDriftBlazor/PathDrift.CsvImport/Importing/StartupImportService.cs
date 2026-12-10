using Grpc.Core;
using Microsoft.Extensions.Options;

namespace PathDrift.CsvImport.Importing;

/// <summary>
/// Imports the data directory once at startup, retrying with exponential backoff while the
/// receiver is unavailable, so the two services can be started in any order.
/// </summary>
public sealed class StartupImportService(
    IServiceScopeFactory scopeFactory,
    IOptions<ImportOptions> options,
    ILogger<StartupImportService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var maxAttempts = options.Value.MaxAttempts;
        var delay = options.Value.InitialRetryDelay;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // A fresh scope per attempt: this service lives for the whole app, but the
                // gRPC client is short-lived by design, so holding one forever would make it
                // a captive dependency.
                using var scope = scopeFactory.CreateScope();
                var importer = scope.ServiceProvider.GetRequiredService<PathImporter>();
                await importer.ImportAllAsync(stoppingToken);
                return;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable && attempt < maxAttempts)
            {
                logger.LogWarning(
                    "Receiver unavailable (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}.",
                    attempt, maxAttempts, delay);
                await Task.Delay(delay, stoppingToken);
                delay *= 2;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Logged rather than rethrown: an unhandled exception here would stop the whole
                // app, and POST /import can still be used once the problem is fixed.
                logger.LogError(ex, "Startup import failed after {Attempt} attempt(s). Use POST /import to retry.", attempt);
                return;
            }
        }
    }
}
