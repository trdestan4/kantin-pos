# Phase 2 Stock Intake Flow

Draft → scan/add lines → edit draft → confirm → transaction → inventory update → stock movement → audit → commit.

- First barcode scan adds one line with quantity `1`.
- Repeated scans increment the same product line.
- Increment adds `1`.
- Decrement subtracts `1`; if the quantity would become zero, the WPF client removes the line.
- Draft changes do not alter inventory.
- Cancelled and confirmed intakes cannot be edited or confirmed again.
- Confirmation uses a database transaction and a conditional `Draft` → `Confirmed` status transition. If validation fails after the transition, the transaction rolls back.
- `StockIntakeConfirmed` audit is written only inside successful confirmation.
