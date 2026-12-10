using Grpc.Core;
using PathDrift.Protocol;

namespace PathDriftBlazor.Services;

public sealed class PingService : Ping.PingBase
{
    public override Task<PingReply> Ping(PingRequest request, ServerCallContext context) =>
        Task.FromResult(new PingReply());
}
