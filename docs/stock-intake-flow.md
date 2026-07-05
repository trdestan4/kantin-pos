# Phase 2 Stock Intake Flow

1. Create a `Draft` stock intake.
2. Scan or manually enter a barcode. Keyboard-wedge scanners are treated as text plus Enter.
3. The server resolves the barcode to one active product.
4. The first scan adds a line with quantity `1`; repeated scans increment the existing line.
5. Draft lines may be incremented, decremented, removed, or cleared.
6. Draft changes do **not** update `InventoryLevels`.
7. Confirm starts a database transaction.
8. For each line the server loads/creates inventory, records before/after quantity, appends a `StockMovement`, and appends audit data.
9. The intake becomes `Confirmed` and the transaction commits.

If any product validation, database constraint, or concurrency step fails, the transaction rolls back and no partial stock update remains. Cancelled intakes cannot be confirmed. Confirmed intakes are immutable and duplicate confirm attempts return a conflict instead of adding stock twice.
