# Phase 2 Concurrency Strategy

KantinPOS is LAN-first and assumes multiple WPF clients can submit server commands concurrently. Clients never submit final authoritative stock; they submit intent such as “confirm this stock intake”.

Phase 2 uses a PostgreSQL transaction for stock confirmation plus the `InventoryLevels.Version` row version mapped to PostgreSQL `xmin`. The intake status is checked inside the transaction so an already confirmed or cancelled intake cannot be processed again. Inventory changes are journaled through append-only `StockMovements`.

Conflicts are returned as explicit API errors such as `ConcurrencyConflict` or `StockIntakeAlreadyFinal`. The server does not blindly retry non-idempotent confirmation because retrying an uncertain stock command can duplicate inventory. Safe retries require the caller to reload the intake and observe its final state. This design prepares Phase 3 sales decrements to use the same authoritative transaction and conflict policy.
