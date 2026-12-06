using EcoRide.Application;
using EcoRide.Infrastructure;
using EcoRide.Domain;
using EcoRide.FleetAnalytics.Grpc;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;

namespace EcoRide.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();
        var connectionString = builder.Configuration.GetConnectionString("ecoride")
            ?? "Server=localhost,1434;Database=EcoRide;User Id=sa;Password=SetViaUserSecrets;TrustServerCertificate=true";
        builder.Services.AddDbContext<EcoRideDbContext>(options => options.UseSqlServer(connectionString));
        builder.Services.AddScoped<ITripWriteRepository, TripWriteRepository>();
        builder.Services.AddScoped<ITripHistoryReader>(_ => new TripHistoryReader(connectionString));
        builder.Services.AddScoped<StartTripCommandHandler>();
        builder.Services.AddScoped<FinishTripCommandHandler>();
        builder.Services.AddGrpcClient<FleetService.FleetServiceClient>(options =>
        {
            options.Address = new Uri(builder.Configuration["FLEET_GRPC_URL"] ?? "https://localhost:7128");
        }); // Uses the platform certificate chain validation. Never bypass TLS validation.
        builder.Services.AddAuthorization();
        builder.Services.AddOpenApi();

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EcoRideDbContext>();
            db.Database.Migrate();
        }
        app.MapDefaultEndpoints();
        if (app.Environment.IsDevelopment()) app.MapOpenApi();
        app.UseAuthorization();

        app.MapPost("/trips/start", async (StartTripCommand command, StartTripCommandHandler handler, CancellationToken ct) =>
        {
            var trip = await handler.HandleAsync(command, ct);
            return Results.Created($"/trips/{trip.Id}", new { trip.Id, trip.VehicleId, trip.Status, trip.StartedAt });
        }).WithName("StartTrip").WithTags("Trips");

        app.MapGet("/trips/history", async (ITripHistoryReader reader, string? vehicleId, CancellationToken ct) =>
            Results.Ok(await reader.GetAsync(new GetTripHistoryQuery(vehicleId), ct)))
            .WithName("GetTripHistory").WithTags("Trips");

        app.MapPost("/trips/{tripId:guid}/finish", async (
            Guid tripId, LocationRequest location, FinishTripCommandHandler handler,
            FleetService.FleetServiceClient fleetClient, IConfiguration configuration, CancellationToken ct) =>
        {
            Trip? trip;
            try
            {
                trip = await handler.HandleAsync(new FinishTripCommand(tripId, location.Latitude, location.Longitude, location.BatteryPercentage), ct);
            }
            catch (InvalidOperationException ex) { return Results.Conflict(new { Error = ex.Message }); }
            catch (ArgumentException ex) { return Results.BadRequest(new { Error = ex.Message }); }
            if (trip is null) return Results.NotFound();

            if (location.BatteryPercentage is < 15)
            {
                var token = configuration["GRPC_API_TOKEN"];
                if (string.IsNullOrWhiteSpace(token))
                    return Results.Problem("Trip was completed, but vehicle lock could not be requested: GRPC_API_TOKEN is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);
                var headers = new Metadata { { "x-api-token", token } };
                try
                {
                    var batteryText = $"{location.BatteryPercentage:0.##}%";
                    var result = await fleetClient.LockVehicleAsync(new LockVehicleRequest
                    {
                        VehicleId = trip.VehicleId,
                        Reason = $"Battery alert ({batteryText})"
                    }, headers, cancellationToken: ct);
                    return Results.Ok(new { Trip = trip, VehicleLock = result.Locked, result.Message });
                }
                catch (RpcException ex)
                {
                    return Results.Problem($"Trip was completed, but the vehicle lock request failed ({ex.StatusCode}). Retry the lock operation.", statusCode: StatusCodes.Status502BadGateway);
                }
            }
            return Results.Ok(new { Trip = trip, VehicleLock = false, Message = "No critical battery alert." });
        }).WithName("FinishTrip").WithTags("Trips");

        app.Run();
    }
}

public sealed record LocationRequest(double Latitude, double Longitude, double? BatteryPercentage);
