
var builder = DistributedApplication.CreateBuilder(args);

// 1. Parámetro secreto compartido por los dos microservicios
var grpcApiToken = builder.AddParameter("grpc-api-token", secret: true);

// 2. Infraestructura
var sqlServer = builder.AddSqlServer("sql", port: 1434)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume()
    .AddDatabase("ecoride");

var redis = builder.AddRedis("redis", port: 6379)
    .WithLifetime(ContainerLifetime.Persistent);

var mongo = builder.AddMongoDB("mongo", port: 27018)
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("fleet");

// 3. Microservicio Fleet Analytics
var fleet = builder.AddDotnetProject(
        "fleet-analytics",
        "../EcoRide.FleetAnalytics/EcoRide.FleetAnalytics.csproj")
    .WithReference(mongo)
    .WithEnvironment("GRPC_API_TOKEN", grpcApiToken)
    .WithHttpHealthCheck("/health");

// 4. Microservicio Trip API
builder.AddDotnetProject(
        "trip-api",
        "../EcoRide.Api/EcoRide.Api.csproj")
    .WithReference(sqlServer)
    .WithReference(redis)
    .WithReference(fleet)
    .WithEnvironment("FLEET_GRPC_URL", fleet.GetEndpoint("https"))
    .WithEnvironment("GRPC_API_TOKEN", grpcApiToken)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

// 5. Iniciar orquestador
builder.Build().Run();
