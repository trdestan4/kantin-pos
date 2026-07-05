# Phase 2 Database Plan

KantinPOS Phase 2 uses PostgreSQL through `KantinPosDbContext`. The server owns all database access; WPF clients call HTTP APIs only.

## Tables

- `Categories`: active/inactive product grouping. `NormalizedName` has a unique filtered index for active categories.
- `Products`: SKU, name, prices, currency, tax rate, active flag and negative-stock policy. SKU is unique when present.
- `ProductBarcodes`: string barcodes with a unique `Barcode` index. Leading zeroes are preserved; values are never numeric.
- `InventoryLevels`: one authoritative row per product, enforced by unique `ProductId`.
- `StockMovements`: append-only stock journal with quantity before/after and source reference.
- `StockIntakes` and `StockIntakeLines`: draft/confirmed/cancelled stock receiving documents. Lines are unique per product within an intake.
- `AuditLogs`: append-only business audit events. Secrets and payment-sensitive data must not be stored here.

## Precision and timestamps

Money columns use `numeric(18,2)`. Stock quantities use `numeric(18,3)` to allow future weighted goods while still supporting piece-based canteen stock. Timestamps are UTC `DateTimeOffset` values.

## Concurrency and migrations

`InventoryLevels` maps PostgreSQL `xmin` as a row-version (`Version`). Stock confirmation runs inside a database transaction and writes stock movements and audit logs before commit. Production startup does not run destructive migrations automatically; operators apply migrations with `dotnet ef database update` using a local secret or environment-supplied connection string.
