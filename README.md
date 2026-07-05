# KantinPOS

KantinPOS is a LAN-first .NET 10 point-of-sale foundation for canteen operations. Phase 1 established the solution, Clean Architecture projects, ASP.NET Core server, WPF/MVVM client, payment abstractions, mock devices, health endpoint and CI. Phase 2 adds the persistent inventory core.

## Implemented after Phase 2

- PostgreSQL persistence with EF Core `KantinPosDbContext`.
- Categories, products, multiple product barcodes, inventory levels, stock movements, stock intakes and audit logs.
- API contracts and HTTP endpoints for catalog, barcode lookup, inventory and stock intake.
- WPF API client boundary and real product, inventory and stock intake view models.
- Keyboard-wedge friendly barcode input normalization.
- Periodic reconnect monitoring with cancellation and non-overlapping health checks.
- Phase 1 technical debt repairs for mock payment terminal DI and invalid-default value objects.

## Not implemented yet

- POS sales checkout, cash sales and card sales workflow.
- Authentication and authorization.
- Advanced reports.
- Real payment terminal, fiscal printer or vendor protocols.

## Local database

Copy `src/KantinPOS.Server/appsettings.Local.template.json` to a local ignored settings file or use environment variables/user secrets. Do not commit real passwords. Apply migrations with EF tooling before running database-backed endpoints.
