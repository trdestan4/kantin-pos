# Payment Terminal Integration
Phase 1 defines terminal abstractions and mock adapters only. No vendor protocol is implemented. Future integrations must preserve provider references, use idempotency, honor cancellation, and handle uncertain states safely.

## Phase 2 technical debt repair

The mock payment terminal factory now returns the dependency-injection managed singleton mock terminal. This prevents tests and development tools from configuring one mock instance while production code uses another hidden instance.
