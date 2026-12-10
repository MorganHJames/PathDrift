using Grpc.Core;

using PathDrift.Contracts.V1;
using PathDrift.Viewer.Models;

namespace PathDrift.Viewer.Services;

/// <summary>
/// gRPC endpoint that receives path points streamed from the importer, one source file per call.
/// </summary>
public sealed class PathIngestService(IPathStore store, ILogger<PathIngestService> logger)
    : PathIngest.PathIngestBase
{
    public override async Task<SendPointsReply> SendPoints(
        IAsyncStreamReader<PathPoint> requestStream, ServerCallContext context)
    {
        var received = new List<ReceivedPoint>();
        string? sourceName = null;

        // Pass the call's token so that if the importer cancels or disconnects,
        // we stop reading straight away instead of waiting on a dead stream.
        await foreach (var message in requestStream.ReadAllAsync(context.CancellationToken))
        {
            var point = ToReceivedPoint(message);

            // One call carries one source, so that source can be replaced as a unit.
            sourceName ??= point.SourceName;
            if (point.SourceName != sourceName)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument,
                    $"All points in one call must share a source; got '{point.SourceName}' after '{sourceName}'."));
            }

            received.Add(point);
        }

        // Commit only once the whole stream has arrived, so the UI never shows half a file.
        if (sourceName is not null)
        {
            store.ReplaceSource(sourceName, received);
        }

        logger.LogInformation("Imported {Count} points from {SourceName}",
            received.Count, sourceName ?? "(empty stream)");

        return new SendPointsReply { PointsReceived = received.Count };
    }

    // Validates at the boundary: an invalid point rejects the whole call with a clear
    // status the sender can act on, rather than storing partial or null data.
    private static ReceivedPoint ToReceivedPoint(PathPoint point)
    {
        if (string.IsNullOrWhiteSpace(point.SourceName))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Point {point.PathId} #{point.Index} has no source name."));
        }

        if (string.IsNullOrWhiteSpace(point.PathId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Point at index {point.Index} in {point.SourceName} has no path ID."));
        }

        if (point.Position is null || point.Rotation is null)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Point {point.PathId} #{point.Index} in {point.SourceName} is missing its position or rotation."));
        }

        return new ReceivedPoint(
            point.SourceName, point.PathId, point.Index,
            point.Position.X, point.Position.Y, point.Position.Z,
            point.Rotation.X, point.Rotation.Y, point.Rotation.Z);
    }
}
