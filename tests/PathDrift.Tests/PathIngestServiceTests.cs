using Grpc.Core;

using PathDrift.Contracts.V1;
using PathDrift.Tests.Support;

namespace PathDrift.Tests;

[TestClass]
public sealed class PathIngestServiceTests
{
    [TestMethod]
    public async Task SendPoints_ValidStream_StoresEveryPointAndConfirmsTheCount()
    {
        using var host = new ViewerHost();

        var reply = await SendAsync(host, Point("run1.csv", "Path_2", 0), Point("run1.csv", "Path_2", 1));

        Assert.AreEqual(2, reply.PointsReceived);
        Assert.AreEqual(2, host.Store.GetPaths().Single().Points.Count);
    }

    [TestMethod]
    public async Task SendPoints_PointWithoutPosition_IsRejectedAndNothingIsStored()
    {
        using var host = new ViewerHost();
        var invalid = Point("run1.csv", "Path_2", 1);
        invalid.Position = null;

        var exception = await Assert.ThrowsExactlyAsync<RpcException>(
            () => SendAsync(host, Point("run1.csv", "Path_2", 0), invalid));

        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
        Assert.AreEqual(0, host.Store.GetPaths().Count);
    }

    [TestMethod]
    public async Task SendPoints_PointsFromTwoSourcesInOneCall_AreRejected()
    {
        using var host = new ViewerHost();

        var exception = await Assert.ThrowsExactlyAsync<RpcException>(
            () => SendAsync(host, Point("run1.csv", "Path_2", 0), Point("run2.csv", "Path_2", 0)));

        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
        Assert.AreEqual(0, host.Store.GetPaths().Count);
    }

    private static async Task<SendPointsReply> SendAsync(ViewerHost host, params PathPoint[] points)
    {
        using var call = host.Client.SendPoints();
        foreach (var point in points)
        {
            await call.RequestStream.WriteAsync(point);
        }

        await call.RequestStream.CompleteAsync();
        return await call;
    }

    private static PathPoint Point(string sourceName, string pathId, int index) => new()
    {
        SourceName = sourceName,
        PathId = pathId,
        Index = index,
        Position = new Vector3 { X = 1, Y = 2, Z = 3 },
        Rotation = new Vector3 { X = 4, Y = 5, Z = 6 },
    };
}
