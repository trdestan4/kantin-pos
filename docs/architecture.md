# Architecture
KantinPOS uses Clean Architecture. Domain contains value objects and payment state primitives. Application defines use-case ports. Infrastructure is reserved for EF Core/PostgreSQL implementation. Server is the authoritative API boundary. Client is WPF/MVVM and communicates via HTTP only.
