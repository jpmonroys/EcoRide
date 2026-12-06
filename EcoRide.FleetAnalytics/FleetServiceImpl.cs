using EcoRide.FleetAnalytics.Grpc;
using Grpc.Core;
using MongoDB.Driver;

namespace EcoRide.FleetAnalytics;

public sealed class FleetServiceImpl(
    IMongoCollection<VehicleStatusDocument> vehicleStatuses,
    ILogger<FleetServiceImpl> logger) : FleetService.FleetServiceBase
{
    public override async Task<LockVehicleResponse> LockVehicle(LockVehicleRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.VehicleId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "VehicleId is required."));

        var now = DateTimeOffset.UtcNow;
        var filter = Builders<VehicleStatusDocument>.Filter.Eq(x => x.VehicleId, request.VehicleId);
        var update = Builders<VehicleStatusDocument>.Update
            .Set(x => x.Locked, true)
            .Set(x => x.LockReason, request.Reason)
            .Set(x => x.LockedAt, now);
        await vehicleStatuses.UpdateOneAsync(filter, update,
            new UpdateOptions<VehicleStatusDocument> { IsUpsert = true }, context.CancellationToken);

        logger.LogInformation("Received gRPC call {Method}", "/ecoRide.fleet.FleetService/LockVehicle");
        logger.LogInformation("Vehicle {VehicleId} locked in MongoDB. Reason: {Reason}", request.VehicleId, request.Reason);
        return new LockVehicleResponse { Locked = true, Message = $"Vehicle {request.VehicleId} locked." };
    }
}
