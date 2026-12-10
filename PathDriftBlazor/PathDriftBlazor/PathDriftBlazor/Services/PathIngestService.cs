using Grpc.Core;
using PathDrift.Contracts.V1;
using PathDriftBlazor.Models;

namespace PathDriftBlazor.Services;

/// <summary>
/// gRPC endpoint that receives path points streamed from the importer.
/// </summary>
public sealed class PathIngestService(IPathStore store, ILogger<PathIngestService> logger)
    : PathIngest.PathIngestBase
{
    public override async Task<SendPointsReply> SendPoints(
        IAsyncStreamReader<PathPoint> requestStream, ServerCallContext context)
    {
        var received = new List<ReceivedPoint>();

        // Pass the call's token so that if the importer cancels or disconnects,
        // we stop reading straight away instead of waiting on a dead stream.
        await foreach (var point in requestStream.ReadAllAsync(context.CancellationToken))
        {
            received.Add(ToReceivedPoint(point));
        }

        // Commit only once the whole stream has arrived, so the UI never shows half an import.
        store.ReplacePaths(received);
        logger.LogInformation("Imported {Count} points", received.Count);

        return new SendPointsReply { PointsReceived = received.Count };
    }

    // Validates at the boundary: an invalid point rejects the whole import with a clear
    // status the sender can act on, rather than storing partial or null data.
    private static ReceivedPoint ToReceivedPoint(PathPoint point)
    {
        if (string.IsNullOrWhiteSpace(point.PathId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Point at index {point.Index} has no path ID."));
        }

        if (point.Position is null || point.Rotation is null)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Point {point.PathId} #{point.Index} is missing its position or rotation."));
        }

        return new ReceivedPoint(
            point.PathId, point.Index,
            point.Position.X, point.Position.Y, point.Position.Z,
            point.Rotation.X, point.Rotation.Y, point.Rotation.Z);
    }
}
