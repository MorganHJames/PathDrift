using Grpc.Core;

namespace PathDrift.CsvImport.Resilience;

/// <summary>
/// Retries an operation while the remote gRPC service is unavailable, doubling the delay
/// after each attempt. Other failures are not retried, because trying again won't fix them.
/// </summary>
public sealed class UnavailableRetryPolicy(ILogger<UnavailableRetryPolicy> logger)
{
    public async Task ExecuteAsync(
        Func<CancellationToken, Task> operation,
        int maxAttempts,
        TimeSpan initialDelay,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);

        var delay = initialDelay;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await operation(cancellationToken);
                return;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable && attempt < maxAttempts)
            {
                logger.LogWarning(
                    "Receiver unavailable (attempt {Attempt} of {MaxAttempts}); retrying in {Delay}.",
                    attempt, maxAttempts, delay);

                // The token ends the wait immediately on shutdown, rather than after the delay.
                await Task.Delay(delay, cancellationToken);
                delay *= 2;
            }
        }
    }
}
