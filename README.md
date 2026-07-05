# KantinPOS

KantinPOS is a LAN-first, offline-capable military canteen POS and inventory foundation. One Windows server owns PostgreSQL in future phases; WPF clients communicate only with the ASP.NET Core API.

## Architecture
Clean Architecture projects: Domain, Application, Infrastructure, Contracts, Server, Client, and DeviceAdapters.

## Prerequisites
Current stable .NET 10 SDK on Windows for full WPF build support.

## Restore
`dotnet restore KantinPOS.sln`

## Build
`dotnet build KantinPOS.sln --configuration Release --no-restore`

## Test
`dotnet test KantinPOS.sln --configuration Release --no-build`

## Run Server
`dotnet run --project src/KantinPOS.Server/KantinPOS.Server.csproj`

## Run Client
`dotnet run --project src/KantinPOS.Client/KantinPOS.Client.csproj` on Windows.

## Development server URL
Default URL is `http://localhost:5000`.

## LAN configuration template
`src/KantinPOS.Server/appsettings.LAN.template.json` documents binding to `http://0.0.0.0:5000` for deployment planning only.

## Implemented in Phase 1
- solution architecture
- real MVVM navigation
- health API
- client server status check
- payment abstractions
- mock payment terminal
- mock receipt printer
- tests
- CI

## Not implemented yet
- real PostgreSQL business schema
- categories
- products
- product barcodes
- real inventory
- stock intake
- sales
- authentication
- authorization
- real payment terminal
- fiscal receipt

## Known limitations
Phase 1 intentionally provides foundations and mocks only; no production payment, fiscal, product, stock, sales, or auth features are implemented.
