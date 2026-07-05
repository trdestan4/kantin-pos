# Architecture
KantinPOS uses Clean Architecture. Domain contains value objects and payment state primitives. Application defines use-case ports. Infrastructure is reserved for EF Core/PostgreSQL implementation. Server is the authoritative API boundary. Client is WPF/MVVM and communicates via HTTP only.

## Phase 2 inventory architecture

Phase 2 keeps the server authoritative. `KantinPOS.Server` exposes DTO-based APIs from `KantinPOS.Contracts`; `KantinPOS.Client` consumes those APIs through typed client services and never references `KantinPosDbContext` or PostgreSQL packages. `KantinPOS.Infrastructure` owns EF Core mappings and PostgreSQL configuration.
