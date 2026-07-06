# Phase 2 Database Plan

KantinPOS Phase 2 uses PostgreSQL through `KantinPosDbContext`. The server owns all database access; WPF clients call HTTP APIs only.

## Tables and relationships

- `Categories`: active/inactive product grouping. Active category normalized names are unique.
- `Products`: optional `CategoryId` references `Categories.Id` with restrict delete behavior.
- `ProductBarcodes`: `ProductId` references `Products.Id`; barcode is globally unique; a partial unique index enforces at most one primary barcode per product.
- `InventoryLevels`: `ProductId` references `Products.Id` and is unique.
- `StockMovements`: `ProductId` references `Products.Id` with restrict delete behavior so history is not casually removed.
- `StockIntakes`: draft/confirmed/cancelled receiving documents.
- `StockIntakeLines`: references both `StockIntakes.Id` and `Products.Id`; `(StockIntakeId, ProductId)` is unique.
- `AuditLogs`: append-only business audit records with JSON details and no secrets.

Money columns use `numeric(18,2)`. Stock quantities use `numeric(18,3)`. Timestamps are UTC `DateTimeOffset` values.

## Migration policy

EF tooling is pinned through the local dotnet tool manifest. Use `dotnet tool restore`, then `dotnet ef database update --project src/KantinPOS.Infrastructure --startup-project src/KantinPOS.Server`. Production startup does not run destructive migrations silently.
