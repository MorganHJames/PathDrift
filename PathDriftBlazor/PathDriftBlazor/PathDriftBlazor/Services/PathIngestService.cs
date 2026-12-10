using Grpc.Core;
using PathDrift.Contracts.V1;

namespace PathDriftBlazor.Services;

/// <summary>
/// gRPC endpoint that receives path points streamed from the importer.
/// </summary>
public sealed class PathIngestService(ILogger<PathIngestService> logger) : PathIngest.PathIngestBase
{
    public override async Task<SendPointsReply> SendPoints(
        IAsyncStreamReader<PathPoint> requestStream, ServerCallContext context)
    {
        var received = 0;

        // Pass the call's token so that if the importer cancels or disconnects,
        // we stop reading straight away instead of waiting on a dead stream.
        await foreach (var point in requestStream.ReadAllAsync(context.CancellationToken))
        {
            logger.LogInformation("Received point {PathId} #{Index}", point.PathId, point.Index);
            received++;
        }

        return new SendPointsReply { PointsReceived = received };
    }
}
