# EcoRide — Trip Service & Fleet Analytics

Solución académica .NET 10 con DDD, CQRS, EF Core, Dapper, Minimal APIs, .NET Aspire, SQL Server, MongoDB, gRPC sobre TLS y diagnóstico LLM mediante Semantic Kernel.

## Requisitos
- .NET 10 SDK.
- Docker Desktop con motor Linux activo.
- Certificado HTTPS de desarrollo confiable para Aspire (`dotnet dev-certs https --trust`).
- Para Docker Compose: OpenSSL instalado y un certificado de servidor TLS firmado por una CA confiable por el contenedor cliente (ver `docs/DOCKER_TLS.md`).
- Para diagnóstico IA: API key de OpenAI (no se almacena en el repositorio).

## Restaurar, compilar y probar
```powershell
dotnet restore .\EcoRide.slnx
dotnet build .\EcoRide.slnx --no-restore
dotnet test .\EcoRide.slnx --no-build
```

## Ejecutar con .NET Aspire (recomendado para desarrollo)
1. Confía el certificado HTTPS de desarrollo: `dotnet dev-certs https --trust`.
2. Configura secretos en Fleet Analytics:
```powershell
dotnet user-secrets init --project .\EcoRide.FleetAnalytics
dotnet user-secrets set "GRPC_API_TOKEN" "<token-largo-aleatorio>" --project .\EcoRide.FleetAnalytics
dotnet user-secrets set "AI:ApiKey" "<api-key>" --project .\EcoRide.FleetAnalytics
```
3. Configura el mismo token en Trip API:
```powershell
dotnet user-secrets init --project .\EcoRide.Api
dotnet user-secrets set "GRPC_API_TOKEN" "<mismo-token>" --project .\EcoRide.Api
```
4. Ejecuta: `dotnet run --project .\EcoRide.AppHost`.

AppHost aprovisiona SQL Server, Redis y MongoDB; configura las referencias de conexión a los servicios. Fleet Analytics consume `ConnectionStrings:fleet` y Trip API consume `ConnectionStrings:ecoride`.

## Endpoints
- Trip API: `POST /trips/start`, `GET /trips/history`, `POST /trips/{tripId}/finish`.
- Fleet Analytics: `POST /telemetry`, `GET /telemetry/{vehicleId}/diagnosis`, `GET /vehicles/{vehicleId}/status`.
- OpenAPI en desarrollo: `/openapi/v1.json`.

## Diagnóstico LLM
Semantic Kernel usa OpenAI Chat Completion. Sin `AI:ApiKey`, el endpoint de diagnóstico responde `503` de forma explícita; no simula IA ni devuelve un diagnóstico determinista etiquetado como generado por un LLM.

## Docker Compose
El Compose requiere `.env` local y un certificado PFX de Fleet Analytics más una CA confiable por Trip API. Ver `docs/DOCKER_TLS.md`. No se incluyen credenciales ni certificados privados en el repositorio.

## Arquitectura
- `EcoRide.Domain`: agregado Trip, Location y reglas de negocio.
- `EcoRide.Application`: comandos/queries y contratos de repositorio.
- `EcoRide.Infrastructure`: EF Core, SQL Server y Dapper.
- `EcoRide.Api`: Minimal API / Trip Service y cliente gRPC.
- `EcoRide.FleetAnalytics`: MongoDB, servidor gRPC y Semantic Kernel.
- `EcoRide.AppHost`: topología local Aspire.
- `EcoRide.ServiceDefaults`: health checks y OpenTelemetry.
