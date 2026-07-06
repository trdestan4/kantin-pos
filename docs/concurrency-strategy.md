# Phase 2 Concurrency Strategy

KantinPOS is LAN-first and multiple WPF clients can submit commands concurrently. Clients never submit authoritative final stock; they submit server commands such as “confirm this stock intake”.

Phase 2 uses a conditional database status transition for stock confirmation: the server updates the intake from `Draft` to `Confirmed` only when the current database status is still `Draft`. If no row is affected, the request returns a conflict and does not update inventory. Inventory changes, stock movements and confirmation audit records are then saved inside the same transaction.

The migration enforces foreign keys, unique barcodes, one inventory row per product, one line per product per intake, and at most one primary barcode per product through a PostgreSQL partial unique index. Phase 3 sales decrements should use the same server-side transaction style and must not blindly retry uncertain non-idempotent operations.
