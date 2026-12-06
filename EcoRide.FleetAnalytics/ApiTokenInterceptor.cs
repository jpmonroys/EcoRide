using System.Security.Cryptography;
using System.Text;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace EcoRide.FleetAnalytics;

public sealed class ApiTokenInterceptor(IConfiguration configuration, ILogger<ApiTokenInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var supplied = context.RequestHeaders.FirstOrDefault(x => x.Key == "x-api-token")?.Value;
        var expected = configuration["GRPC_API_TOKEN"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            logger.LogCritical("GRPC_API_TOKEN is not configured; refusing gRPC request.");
            throw new RpcException(new Status(StatusCode.Unauthenticated, "gRPC authentication is not configured."));
        }
        var valid = !string.IsNullOrEmpty(supplied) && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(supplied), Encoding.UTF8.GetBytes(expected));
        if (!valid)
        {
            logger.LogWarning("Rejected gRPC call with missing or invalid API token.");
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Invalid API token."));
        }
        logger.LogInformation("Metadata authentication successful for {Method}.", context.Method);
        return await continuation(request, context);
    }
}
