using Grpc.Core;

using Microsoft.Extensions.Logging.Abstractions;

using PathDrift.CsvImport.Resilience;

namespace PathDrift.Tests;

[TestClass]
public sealed class UnavailableRetryPolicyTests
{
    private readonly UnavailableRetryPolicy _policy = new(NullLogger<UnavailableRetryPolicy>.Instance);

    [TestMethod]
    public async Task ExecuteAsync_RetriesWhileUnavailable_ThenSucceeds()
    {
        var attempts = 0;

        await _policy.ExecuteAsync(
            _ =>
            {
                attempts++;
                if (attempts < 3)
                {
                    throw Unavailable();
                }

                return Task.CompletedTask;
            },
            maxAttempts: 5,
            initialDelay: TimeSpan.Zero,
            CancellationToken.None);

        Assert.AreEqual(3, attempts);
    }

    [TestMethod]
    public async Task ExecuteAsync_GivesUpAfterMaxAttempts()
    {
        var attempts = 0;

        var ex = await Assert.ThrowsExactlyAsync<RpcException>(() => _policy.ExecuteAsync(
            _ =>
            {
                attempts++;
                throw Unavailable();
            },
            maxAttempts: 3,
            initialDelay: TimeSpan.Zero,
            CancellationToken.None));

        Assert.AreEqual(3, attempts);
        Assert.AreEqual(StatusCode.Unavailable, ex.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteAsync_DoesNotRetryOtherErrors()
    {
        var attempts = 0;

        await Assert.ThrowsExactlyAsync<RpcException>(() => _policy.ExecuteAsync(
            _ =>
            {
                attempts++;
                throw new RpcException(new Status(StatusCode.InvalidArgument, "bad data"));
            },
            maxAttempts: 5,
            initialDelay: TimeSpan.Zero,
            CancellationToken.None));

        // Retrying bad data would only fail the same way again.
        Assert.AreEqual(1, attempts);
    }

    [TestMethod]
    public async Task ExecuteAsync_StopsWaitingWhenCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var attempts = 0;

        // An hour-long delay: the test only finishes quickly if cancelling ends the wait.
        await Assert.ThrowsAsync<OperationCanceledException>(() => _policy.ExecuteAsync(
            _ =>
            {
                attempts++;
                cancellation.Cancel();
                throw Unavailable();
            },
            maxAttempts: 5,
            initialDelay: TimeSpan.FromHours(1),
            cancellation.Token));

        Assert.AreEqual(1, attempts);
    }

    private static RpcException Unavailable() =>
        new(new Status(StatusCode.Unavailable, "receiver down"));
}
