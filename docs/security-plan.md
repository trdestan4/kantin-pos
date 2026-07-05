# Security Plan
Future phases must add authentication, authorization, audit logging, server-side validation, and secrets management. Client totals are never authoritative. Financial operations must be transactional and permission checked on the server.

## Phase 2 unauthenticated MVP boundary

Authentication is still not implemented. The server nevertheless validates product, barcode and stock-intake commands and does not trust client-submitted financial or stock totals as authoritative. WPF clients do not receive database credentials.
