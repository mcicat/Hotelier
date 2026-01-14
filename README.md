# Hotelier

Hotelier is a sample hotel management app built with .NET 10, featuring a Blazor Server front end, a .NET MAUI client, shared components, and PostgreSQL persistence. An Aspire AppHost orchestrates local infrastructure (Postgres) and a migrator that applies the database schema.

## Projects
- `Hotelier.AppHost` => Aspire host that provisions Postgres and orchestrates dependent apps.
- `Hotelier.Migrator` => Console app that applies `schema.sql` to the Postgres database (no seeding).
- `Hotelier.Web` => Blazor Server app (interactive server render mode).
- `Hotelier` => .NET MAUI app (BlazorWebView).
- `Hotelier.Shared` => Shared UI, services, and auth state provider.
- `Hotelier.Core` => Domain models, validation, and `PostgresRoomOccupancyService`.
- `Hotelier.ServiceDefaults` => Cross-cutting service defaults (health checks, telemetry).
- `Hotelier.Tests` => Tests for core services.

## Prerequisites
- .NET SDK 10.0
- PostgreSQL (managed by Aspire locally) or your own Postgres instance
- Docker (required for Testcontainers-based tests)

## Database & Migrator
Schema lives in `Hotelier.Core/Services/Persistence/Schema/schema.sql`. There is no seed applied by the migrator.

`Hotelier.Migrator` expects `ConnectionStrings:roomoccupancy`. It loads configuration from JSON (optional), environment variables, and command line.

Example manual run:
```sh
dotnet run --project Hotelier.Migrator -- \
  --ConnectionStrings:roomoccupancy="Host=localhost;Port=5432;Database=roomoccupancy;Username=postgres;Password=postgres"
```

## Running with Aspire (recommended)
Aspire provisions Postgres, runs the migrator, then starts the apps.

```sh
dotnet run --project Hotelier.AppHost
```

Aspire wiring:
- Adds `postgres` with database `roomoccupancy`.
- Runs `migrator` with a reference to the DB.
- Starts `hotelier-web` (Blazor) and `hotelier` (MAUI) after the migrator completes.

Connection strings flow automatically via Aspire references to both apps.

## Running Blazor Server without Aspire
Supply the connection string yourself (user secrets, environment, or CLI).

User secrets (from `Hotelier.Web` directory):
```sh
dotnet user-secrets set "ConnectionStrings:roomoccupancy" "Host=...;Database=...;Username=...;Password=..."
dotnet run --project Hotelier.Web
```

Command line:
```sh
dotnet run --project Hotelier.Web -- \
  --ConnectionStrings:roomoccupancy="Host=...;Database=...;Username=...;Password=..."
```

## Running MAUI without Aspire
The MAUI app will:
- Use `ConnectionStrings:roomoccupancy` if present.
- Fall back to `InMemoryRoomOccupancyService` when missing.

Provide the connection string via environment or MSBuild property, e.g.:
```sh
dotnet build Hotelier/Hotelier.csproj /p:ConnectionStrings:roomoccupancy="Host=...;Database=...;Username=...;Password=..."
```

Or set user secrets on the `Hotelier` project:
```sh
dotnet user-secrets set "ConnectionStrings:roomoccupancy" "Host=...;Database=...;Username=...;Password=..."
```

## Authentication
- Simple in-memory authentication via `SimpleAuthenticationStateProvider`.
- Default credentials: `admin` / `password`.
- Used by both Blazor and MAUI (shared auth service).

## Validation & Services
- Room and group validation via `ValidationRulesCollection`.
- Postgres implementation: `PostgresRoomOccupancyService` (uses Npgsql/Dapper).
- In-memory implementation: `InMemoryRoomOccupancyService` (fallback in MAUI when no DB).

## Schema
Schema script: `Hotelier.Core/Services/Persistence/Schema/schema.sql`
- Tables: `travel_groups`, `travellers`, `rooms`, `room_occupants`.
- Indexes for lookup performance.
- No seed data applied by the migrator.

## Tests
Run all tests:
```sh
dotnet test
```

`Hotelier.Tests/Core/Services/PostgresRoomOccupancyServiceTests` use Testcontainers to spin up Postgres; ensure Docker is running.

## Configuration
- Logging defaults in `appsettings.json` / `appsettings.Development.json` (per project).
- Connection string key: `ConnectionStrings:roomoccupancy`.
- HTTPS redirection enabled in web app; Blazor Server uses interactive server components.

## Quick Commands
- AppHost (full stack): `dotnet run --project Hotelier.AppHost`
- Blazor only (with custom connection string): `dotnet run --project Hotelier.Web -- --ConnectionStrings:roomoccupancy="..."`
- Migrator only: `dotnet run --project Hotelier.Migrator -- --ConnectionStrings:roomoccupancy="..."`
- Tests: `dotnet test`

## Notes
- No automatic seeding in migrator; if you want sample data, run `seed.sql` manually (not part of migrator).
- MAUI uses BlazorWebView and shares UI with the web project.
- Aspire service defaults provide health endpoints and telemetry when enabled.
