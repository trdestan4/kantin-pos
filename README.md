# KantinPOS

KantinPOS is a LAN-first .NET 10 canteen POS foundation. The server is authoritative, WPF clients communicate over HTTP, and PostgreSQL credentials remain on the server.

## Architecture

- `KantinPOS.Domain`: money, payment value objects, catalog, inventory, stock intake and audit entities.
- `KantinPOS.Application`: application ports.
- `KantinPOS.Infrastructure`: EF Core/Npgsql persistence and migrations.
- `KantinPOS.Contracts`: DTOs shared by server and client.
- `KantinPOS.Server`: ASP.NET Core API.
- `KantinPOS.Client`: WPF/MVVM client with typed API clients.
- `KantinPOS.DeviceAdapters`: mock payment terminal and receipt printer adapters.

## Prerequisites

- .NET 10 SDK
- PostgreSQL 17+ for database-backed development/tests
- Windows for running the WPF client

## Restore, build and test

```bash
dotnet tool restore
dotnet restore KantinPOS.sln
dotnet build KantinPOS.sln --configuration Release --no-restore
dotnet test KantinPOS.sln --configuration Release --no-build
```

## PostgreSQL setup

Use local secrets, environment variables, or an untracked settings file for:

```json
{
  "ConnectionStrings": {
    "KantinPosDatabase": "Host=localhost;Port=5432;Database=kantinpos;Username=kantinpos;Password=LOCAL_SECRET"
  }
}
```

Do not commit real passwords. A safe template is in `src/KantinPOS.Server/appsettings.Local.template.json`.

Apply migrations:

```bash
dotnet ef database update --project src/KantinPOS.Infrastructure --startup-project src/KantinPOS.Server
```

Run the server:

```bash
dotnet run --project src/KantinPOS.Server
```

Run the WPF client on Windows:

```bash
dotnet run --project src/KantinPOS.Client
```

## Health endpoints

- `/health/live`: API process liveness; does not require database connectivity.
- `/health` and `/health/ready`: readiness; reports `503` when the database is not configured or unreachable.

## CI

The workflow keeps a Windows build/test job and adds a PostgreSQL-backed Ubuntu integration job with a service container and test-only credentials.

## Implemented in Phase 2

- PostgreSQL EF Core persistence for catalog, barcodes, inventory, stock intakes, stock movements and audit logs.
- DTO-based category, product, barcode, inventory and stock-intake APIs.
- WPF Products, Inventory and Stock Intake visual pages.
- Barcode-first stock intake with repeated-scan increment behavior.
- Mock payment terminal DI singleton repair.
- Periodic reconnect monitoring with UI-thread-safe status updates.

## Not implemented yet

- POS sales checkout.
- Cash/card sales workflow.
- Authentication and authorization.
- Advanced reports.
- Real payment terminal, fiscal printer or vendor protocols.

## Known limitations

This branch is Phase 2 only. Production deployment still requires operator-managed PostgreSQL backup/restore, authentication/authorization in a future phase, and real vendor protocol integrations in later phases.
