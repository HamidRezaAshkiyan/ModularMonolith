# AGENTS.md — ModularMonolith

## Overview
Educational reference implementation of a **Modular Monolith** in ASP.NET Core (.NET 10), combining Clean Architecture with an in-process event-driven architecture. Four independent domain modules (**Catalog**, **Orders**, **Payments**, **Notifications**) run in a single web host with isolated SQLite databases (or in-memory storage for Notifications) and strict contract-only cross-module boundaries.

## Tech Stack & Requirements
- **Runtime / SDK**: .NET 10 (`net10.0`)
- **Language**: C# (`Nullable` and `ImplicitUsings` enabled)
- **Web Framework**: ASP.NET Core Minimal APIs (`ModularMonolith.Api`)
- **Persistence**: `Microsoft.EntityFrameworkCore.Sqlite` (`10.0.12`) — separate SQLite DB per stateful module (`catalog.db`, `orders.db`, `payments.db`)
- **Messaging / CQRS**: `MediatR` (`12.4.1`) + custom `InMemoryEventBus` and `EventHistoryStore` in `ModularMonolith.Shared.Infrastructure`
- **Testing**: Custom console verification harness (`tests/ModularMonolith.Tests/Program.cs`, not xUnit/NUnit)

## Repository Structure
```text
ModularMonolith/
├── ModularMonolith.sln
├── nuget.config                                 # IMPORTANT: pinned to local NuGet cache
├── src/
│   ├── Host/ModularMonolith.Api/                # Composition root, Program.cs, appsettings.json
│   │   └── Endpoints/EventAuditEndpoints.cs     # GET /api/events/history
│   ├── Shared/
│   │   ├── ModularMonolith.Shared.Kernel/       # Entity, AggregateRoot, Result<T>, IEventBus, IIntegrationEvent
│   │   └── ModularMonolith.Shared.Infrastructure/ # InMemoryEventBus, EventHistoryStore, IModule, ModuleExtensions
│   └── Modules/
│       ├── Catalog/                             # ModularMonolith.Catalog + ModularMonolith.Catalog.Contracts
│       ├── Orders/                              # ModularMonolith.Orders + ModularMonolith.Orders.Contracts
│       ├── Payments/                            # ModularMonolith.Payments + ModularMonolith.Payments.Contracts
│       └── Notifications/                       # ModularMonolith.Notifications (pure event consumer)
└── tests/
    └── ModularMonolith.Tests/                   # Executable console verification suite (Program.cs)
```

## Architecture & Key Flows
- **Entry Point**: `src/Host/ModularMonolith.Api/Program.cs` registers `AddSharedInfrastructure()` and each module via `AddModule<TModule>(builder.Configuration)` (`CatalogModule`, `OrdersModule`, `PaymentsModule`, `NotificationsModule`), then maps module endpoints (`app.MapModuleEndpoints()`) and `/api/events/history` (`app.MapEventAuditEndpoints()`).
- **Module Boundaries**: Modules only reference other modules' `*.Contracts` projects — never internal entities, repositories, or `DbContext` types.
- **Synchronous Cross-Module Query**: `Orders` calls `ICatalogModule` (from `ModularMonolith.Catalog.Contracts`) to validate product existence, price, and stock during `PlaceOrderCommand`.
- **Asynchronous Event Cascade**:
  1. `POST /api/orders` persists an order (`PendingPayment`) in `OrdersDbContext` and publishes `OrderPlacedIntegrationEvent`.
  2. `Payments` (`OrderPlacedEventHandler`) processes payment and publishes `PaymentCompletedIntegrationEvent` (or `PaymentFailedIntegrationEvent`); `Notifications` logs confirmation.
  3. `Orders` updates status to `Paid`, `Catalog` (`PaymentCompletedEventHandler`) deducts stock and publishes `ProductStockDeductedIntegrationEvent`, and `Notifications` logs the receipt.
- **Event Audit**: Every published event and its executed handlers are recorded in `EventHistoryStore` and exposed at `GET /api/events/history`.

## Development & Commands
- **Build solution**:
  ```bash
  dotnet build -m:1 --disable-build-servers
  ```
- **Run verification test suite** (console app, not `dotnet test`):
  ```bash
  dotnet run --project tests/ModularMonolith.Tests/ModularMonolith.Tests.csproj --no-build
  ```
- **Run Web API**:
  ```bash
  dotnet run --project src/Host/ModularMonolith.Api/ModularMonolith.Api.csproj
  ```
  Default launch URL is `http://localhost:5123`. Sample requests are also in `src/Host/ModularMonolith.Api/ModularMonolith.Api.http`.

## Configuration & Environment
- `src/Host/ModularMonolith.Api/appsettings.json` defines three SQLite connection strings:
  - `ConnectionStrings:CatalogDb` (`Data Source=catalog.db`)
  - `ConnectionStrings:OrdersDb` (`Data Source=orders.db`)
  - `ConnectionStrings:PaymentsDb` (`Data Source=payments.db`)
- No external services, Docker containers, or secrets are required.

## Conventions & Gotchas
- **Offline `nuget.config`**: `nuget.config` clears default package sources and points `local_cache` to `/Users/hamidrezaashkiyan/.nuget/packages`. On other machines or when adding new NuGet packages, restore will fail unless `nuget.config` is updated or overridden.
- **Tests are an executable console project**: `ModularMonolith.Tests` has `<OutputType>Exe</OutputType>` with no test framework runner; run it with `dotnet run --project tests/ModularMonolith.Tests/...`, not `dotnet test`.
- **SQLite artifacts in Host directory**: Running the API creates `catalog.db`, `orders.db`, `payments.db` (plus `-shm`/`-wal` files) in `src/Host/ModularMonolith.Api/`.
- **Strict module isolation**: When adding cross-module behavior, add DTOs/interfaces/events to `*.Contracts` rather than referencing a module's implementation project.
