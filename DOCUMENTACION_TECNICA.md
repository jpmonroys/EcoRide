# EcoRide — Documentación técnica y matriz de cumplimiento

## 1. Objetivo

EcoRide implementa dos microservicios desacoplados para gestionar viajes de scooters y analizar telemetría de flota. La solución utiliza .NET 10, DDD, CQRS, EF Core, Dapper, Minimal APIs, .NET Aspire, SQL Server, MongoDB, gRPC sobre TLS, Semantic Kernel y OpenTelemetry.

## 2. Estructura de la solución

- `EcoRide.Domain`: agregado `Trip`, objeto de valor `Location`, factoría `TripFactory` y reglas de ciclo de vida.
- `EcoRide.Domain.Tests`: pruebas xUnit y `TripBuilder`.
- `EcoRide.Application`: `StartTripCommand`, `FinishTripCommand`, handlers, query y contratos de repositorio/lectura.
- `EcoRide.Infrastructure`: persistencia SQL Server con EF Core y consultas Dapper.
- `EcoRide.Api`: Trip Service, Minimal APIs y cliente gRPC.
- `EcoRide.FleetAnalytics`: Fleet Analytics, MongoDB, servidor gRPC y Semantic Kernel.
- `EcoRide.AppHost`: topología local declarativa de SQL Server, Redis, MongoDB y ambos servicios.
- `EcoRide.ServiceDefaults`: health checks, descubrimiento y OpenTelemetry.

## 3. Respuesta a los diez pasos del taller

### Paso 1 — DDD, agregado y TDD

`Trip` es la raíz del agregado. Su constructor de dominio es `internal`; `TripFactory` controla la creación. `Location` es un objeto de valor inmutable con validación de coordenadas finitas y rangos geográficos. Los métodos `Start`, `Finish` y `Cancel` protegen las transiciones permitidas. Las pruebas xUnit cubren creación, inicio, doble inicio, finalización, finalización inválida, cancelación y coordenadas inválidas.

### Paso 2 — CQRS

`StartTripCommandHandler` y `FinishTripCommandHandler` gestionan las escrituras mediante `ITripWriteRepository` y EF Core. `GetTripHistoryQuery` utiliza `ITripHistoryReader`; `TripHistoryReader` consulta SQL Server directamente con Dapper, sin materializar agregados EF Core.

### Paso 3 — Minimal APIs

Trip API publica `POST /trips/start`, `GET /trips/history` y `POST /trips/{tripId}/finish`. Fleet Analytics publica `POST /telemetry`, `GET /telemetry/{vehicleId}/diagnosis` y `GET /vehicles/{vehicleId}/status`. OpenAPI se expone en desarrollo mediante `/openapi/v1.json`.

### Paso 4 — Aspire e infraestructura

AppHost declara SQL Server, Redis, MongoDB, Fleet Analytics y Trip API. Los servicios reciben sus conexiones por referencias Aspire; no dependen de direcciones localhost dentro de los contenedores.

### Paso 5 — EF Core y migraciones

`EcoRideDbContext` configura `Trip` con Fluent API y mapea `Location` como tipo owned. Se conserva la migración inicial. Las versiones de EF Core Design, SqlServer y Tools se alinean en 10.0.15.

### Paso 6 — Fleet Analytics y MongoDB

Fleet Analytics almacena telemetría en la colección `telemetry`. El estado operacional del vehículo se almacena separadamente en `vehicle-status`, evitando que una operación de bloqueo dependa de que ya exista un documento de telemetría. Se consume `ConnectionStrings:fleet` proporcionada por Aspire.

### Paso 7 — Contrato y seguridad gRPC

`fleet.proto` define `LockVehicle`. El servidor valida `x-api-token` mediante interceptor y comparación en tiempo constante. El cliente usa validación TLS estándar del sistema operativo. No se omite la validación de certificados. Los secretos se suministran mediante User Secrets o variables de entorno.

### Paso 8 — Integración gRPC

Al finalizar el viaje, si el nivel de batería es inferior a 15%, Trip API invoca `LockVehicle` síncronamente. Fleet Analytics realiza un upsert del estado del vehículo en MongoDB. Si la llamada falla, la API devuelve un error explícito indicando que el viaje ya se finalizó y que el bloqueo no se confirmó. Este flujo síncrono no implementa por sí solo un patrón Outbox ni garantiza reintentos durables.

### Paso 9 — Inteligencia artificial

`TelemetryMaintenancePlugin` prepara un prompt fundamentado en el JSON de telemetría. `MaintenanceDiagnosisService` invoca Semantic Kernel con el conector OpenAI y un LLM configurado. Si no existe `AI:ApiKey`, el endpoint devuelve HTTP 503; no presenta reglas deterministas como si fueran una respuesta generada por IA. El LLM debe expresar incertidumbre y recomendaciones, no declarar causas físicas como hechos comprobados.

### Paso 10 — Integración y observabilidad

`EcoRide.ServiceDefaults` configura health checks, métricas y trazas OpenTelemetry. AppHost proporciona el dashboard de Aspire. La ejecución integral debe demostrarse localmente con SQL Server, MongoDB, gRPC y una clave LLM configurada. El paquete no incluye capturas ni resultados de ejecución, por lo que la validación dinámica debe completarse en el equipo de desarrollo.

## 4. Configuración y ejecución

### 4.1 Requisitos

- .NET 10 SDK.
- Docker Desktop con motor Linux activo.
- Certificados HTTPS de desarrollo confiables para Aspire.
- Para Compose: OpenSSL, certificado PFX de Fleet Analytics y CA instalada en el contenedor cliente.
- API key de OpenAI para habilitar el diagnóstico LLM.

### 4.2 Compilar y probar

```powershell
dotnet restore .\EcoRide.slnx
dotnet build .\EcoRide.slnx --no-restore
dotnet test .\EcoRide.slnx --no-build
```

### 4.3 Aspire

```powershell
dotnet dev-certs https --trust
dotnet user-secrets init --project .\EcoRide.FleetAnalytics
dotnet user-secrets set "GRPC_API_TOKEN" "<token-aleatorio-largo>" --project .\EcoRide.FleetAnalytics
dotnet user-secrets set "AI:ApiKey" "<api-key>" --project .\EcoRide.FleetAnalytics
dotnet user-secrets init --project .\EcoRide.Api
dotnet user-secrets set "GRPC_API_TOKEN" "<el-mismo-token>" --project .\EcoRide.Api
dotnet run --project .\EcoRide.AppHost
```

### 4.4 Docker Compose

Copiar `.env.example` a `.env`, reemplazar todos los valores de ejemplo por secretos fuertes y ejecutar `scripts/generate-dev-certs.ps1`. El script crea una CA local y un certificado de servidor con SAN `fleet-analytics`/`localhost`. El Dockerfile de Trip API instala la CA pública en el almacén de confianza. La clave privada y el PFX no deben versionarse.

```powershell
Copy-Item .env.example .env
# Editar .env con contraseñas y token únicos
.\scripts\generate-dev-certs.ps1
docker compose up --build
```

## 5. Seguridad

- No almacenar API keys, tokens, contraseñas ni PFX privados en Git.
- Rotar cualquier credencial que haya sido incluida en versiones previas del paquete o repositorio.
- No desactivar la validación de certificados TLS.
- `.env`, PFX y claves privadas están excluidos mediante `.gitignore`.
- Para producción, utilizar un gestor de secretos y certificados emitidos por una CA de confianza.

## 6. Brechas que requieren validación operativa

1. Ejecutar restore/build/test con .NET 10 SDK en Windows.
2. Ejecutar AppHost y comprobar el estado saludable de los recursos.
3. Probar una finalización con batería inferior a 15% y confirmar el registro en `vehicle-status`.
4. Probar una finalización sin alerta de batería.
5. Configurar AI API key y comprobar que el diagnóstico es generado por el LLM; sin clave, confirmar HTTP 503.
6. Verificar trazas, métricas y logs distribuidos en Aspire Dashboard.
7. Considerar Outbox/reintentos durables si el alcance se amplía más allá de la llamada gRPC síncrona exigida en el taller.
