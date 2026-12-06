using EcoRide.FleetAnalytics;
using EcoRide.FleetAnalytics.Grpc;
using Microsoft.SemanticKernel;
using MongoDB.Driver;

namespace EcoRide.FleetAnalytics;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();
        builder.WebHost.ConfigureKestrel(options =>
            options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2));

        builder.Services.AddGrpc(options => options.Interceptors.Add<ApiTokenInterceptor>());
        builder.Services.AddSingleton<ApiTokenInterceptor>();

        var mongoConnection = builder.Configuration.GetConnectionString("fleet")
            ?? builder.Configuration["MONGO_CONNECTION_STRING"]
            ?? "mongodb://localhost:27018";
        builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnection));
        builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase("ecoride-fleet"));
        builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<TelemetryDocument>("telemetry"));
        builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoDatabase>().GetCollection<VehicleStatusDocument>("vehicle-status"));

       var modelId = builder.Configuration["AI:ModelId"] ?? "qwen2.5:7b";
        var ollamaEndpoint = builder.Configuration["AI:Endpoint"] ?? "http://localhost:11434";

        var ollamaHttpClient = new HttpClient
        {
            BaseAddress = new Uri(ollamaEndpoint),
            Timeout = TimeSpan.FromMinutes(5)
        };

        var kernelBuilder = Kernel.CreateBuilder();

        #pragma warning disable SKEXP0070
        kernelBuilder.AddOllamaChatCompletion(
            modelId: modelId,
            httpClient: ollamaHttpClient);
        #pragma warning restore SKEXP0070

        var kernel = kernelBuilder.Build();
        kernel.Plugins.AddFromObject(new TelemetryMaintenancePlugin(), "TelemetryMaintenance");

        builder.Services.AddSingleton(kernel);
        builder.Services.AddScoped<MaintenanceDiagnosisService>();

        builder.Services.AddAuthorization();
        builder.Services.AddOpenApi();
        var app = builder.Build();
        app.MapDefaultEndpoints();
        if (app.Environment.IsDevelopment()) app.MapOpenApi();
        app.UseAuthorization();
        app.MapGrpcService<FleetServiceImpl>();

        app.MapPost("/telemetry", async (TelemetryDocument document, IMongoCollection<TelemetryDocument> telemetry, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(document.VehicleId)) return Results.BadRequest("VehicleId is required.");
            if (document.BatteryPercentage is < 0 or > 100) return Results.BadRequest("BatteryPercentage must be between 0 and 100.");
            if (!double.IsFinite(document.GForce) || document.GForce < 0) return Results.BadRequest("GForce must be a finite non-negative number.");
            if (document.CapturedAt == default) document.CapturedAt = DateTimeOffset.UtcNow;
            await telemetry.InsertOneAsync(document, cancellationToken: ct);
            return Results.Created($"/telemetry/{document.VehicleId}", document);
        }).WithTags("Telemetry");

        app.MapGet("/telemetry/{vehicleId}/diagnosis", async (
            string vehicleId, IMongoCollection<TelemetryDocument> telemetry,
            MaintenanceDiagnosisService diagnosisService, CancellationToken ct) =>
        {
            var records = await telemetry.Find(x => x.VehicleId == vehicleId)
                .SortByDescending(x => x.CapturedAt).Limit(100).ToListAsync(ct);
            if (records.Count == 0) return Results.NotFound();
            try
            {
                var diagnosis = await diagnosisService.DiagnoseAsync(records, ct);
                return Results.Ok(new { VehicleId = vehicleId, RecordsAnalyzed = records.Count, Diagnosis = diagnosis, GeneratedBy = "Semantic Kernel + LLM" });
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("AI is not configured", StringComparison.Ordinal))
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }).WithTags("Telemetry");

        app.MapGet("/vehicles/{vehicleId}/status", async (string vehicleId, IMongoCollection<VehicleStatusDocument> statuses, CancellationToken ct) =>
        {
            var status = await statuses.Find(x => x.VehicleId == vehicleId).FirstOrDefaultAsync(ct);
            return status is null ? Results.NotFound() : Results.Ok(status);
        }).WithTags("Fleet");
        app.Run();
    }
}
