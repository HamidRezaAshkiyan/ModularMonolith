# Modular Monolith in ASP.NET Core (.NET 10)

A production-grade, educational reference implementation of a **Modular Monolith** backend application built with **ASP.NET Core**, **Clean Architecture**, and an **Event-Driven Architecture**.

---

## 🏛 Architecture Overview

A **Modular Monolith** combines the simplicity of single-process deployment with the strict architectural boundaries and loose coupling of microservices.

```
+-----------------------------------------------------------------------------------+
|                               ModularMonolith.Api                                 |
|                               (Host / Composition)                                |
+---------+-------------------+--------------------+--------------------+-----------+
          |                   |                    |                    |
          v                   v                    v                    v
+------------------+ +------------------+ +------------------+ +--------------------+
|  Catalog Module  | |  Orders Module   | | Payments Module  | |Notifications Module|
|                  | |                  | |                  | |                    |
| - Domain         | | - Domain         | | - Domain         | | - NotificationStore|
| - Application    | | - Application    | | - Application    | | - Event Handlers   |
| - Infrastructure | | - Infrastructure | | - Infrastructure | | - Endpoints        |
| - Endpoints      | | - Endpoints      | | - Endpoints      | +--------------------+
+--------+---------+ +--------+---------+ +--------+---------+          ^
         |                    |                    |                    |
         v                    v                    v                    |
+------------------+ +------------------+ +------------------+          |
|Catalog.Contracts | | Orders.Contracts | |Payments.Contracts|          |
+--------+---------+ +--------+---------+ +--------+---------+          |
         ^                    ^                    ^                    |
         |                    |                    |                    |
+--------+--------------------+--------------------+--------------------+-----------+
|                           Shared.Infrastructure                                   |
|                (In-Memory Event Bus, Module Registrations, Event Audit)            |
+-----------------------------------------------------------------------------------+
|                               Shared.Kernel                                       |
|             (Entity, AggregateRoot, IIntegrationEvent, Result<T>)                 |
+-----------------------------------------------------------------------------------+
```

---

## 🎯 4 Independent Modules

| Module | Responsibility | Internal Persistence | Public Contract Exposure |
| :--- | :--- | :--- | :--- |
| **Catalog** | Products, pricing, and inventory stock | `CatalogDbContext` (SQLite `catalog.db`) | `ICatalogModule` (synchronous query), `ProductStockDeductedIntegrationEvent` |
| **Orders** | Cart checkout, order state lifecycle (`PendingPayment` -> `Paid` / `Cancelled`) | `OrdersDbContext` (SQLite `orders.db`) | `OrderPlacedIntegrationEvent`, `OrderStatusChangedIntegrationEvent` |
| **Payments** | Payment processing, transaction simulation | `PaymentsDbContext` (SQLite `payments.db`) | `PaymentCompletedIntegrationEvent`, `PaymentFailedIntegrationEvent` |
| **Notifications** | Alerts, emails, receipts triggered across modules | In-Memory `NotificationStore` | Pure event consumer (listens to orders & payments) |

---

## 🔄 How the Pieces Interact

In a modular monolith, modules must **never** reference each other's internal domain entities, repositories, or `DbContext` instances. There are only two sanctioned interaction mechanisms:

### 1. Asynchronous Event-Driven Interaction (Decoupled, Eventual Consistency)
Used when a state change in one module needs to trigger actions in other modules.

```mermaid
sequenceDiagram
    autonumber
    actor Client
    participant Orders as Orders Module
    participant EventBus as In-Memory EventBus
    participant Payments as Payments Module
    participant Catalog as Catalog Module
    participant Notifications as Notifications Module

    Client->>Orders: POST /api/orders
    Orders->>Orders: Persist Order (Status: PendingPayment)
    Orders->>EventBus: Publish(OrderPlacedIntegrationEvent)
    
    par Event Distribution
        EventBus->>Payments: OrderPlacedEventHandler
        EventBus->>Notifications: OrderPlacedNotificationHandler (Sends confirmation)
    end

    Payments->>Payments: Process Payment & Record Transaction
    Payments->>EventBus: Publish(PaymentCompletedIntegrationEvent)

    par Event Distribution
        EventBus->>Orders: PaymentCompletedEventHandler (Status -> Paid)
        EventBus->>Catalog: PaymentCompletedEventHandler (Deduct Stock)
        EventBus->>Notifications: PaymentCompletedNotificationHandler (Sends receipt)
    end

    Catalog->>EventBus: Publish(ProductStockDeductedIntegrationEvent)
```

### 2. Synchronous Contract Query (Immediate Consistency)
Used when a module needs data immediately to validate a command.
- **Example:** When placing an order, the `Orders` module calls `ICatalogModule.GetProductByIdAsync()` to verify the product exists, fetch the current price, and verify stock availability.
- **Enforcement:** `Orders` references **only** `ModularMonolith.Catalog.Contracts`. It cannot touch `CatalogDbContext` or internal `Product` entity methods.

---

## 📂 Project Structure

```
ModularMonolith/
├── ModularMonolith.sln
├── src/
│   ├── Host/
│   │   └── ModularMonolith.Api/                 # Web API composition root
│   │       ├── Program.cs
│   │       ├── appsettings.json
│   │       └── Endpoints/EventAuditEndpoints.cs # GET /api/events/history
│   │
│   ├── Shared/
│   │   ├── ModularMonolith.Shared.Kernel/       # AggregateRoot, Entity, IDomainEvent, IIntegrationEvent, Result<T>
│   │   └── ModularMonolith.Shared.Infrastructure/ # InMemoryEventBus, IModule, EventHistoryStore
│   │
│   └── Modules/
│       ├── Catalog/
│       │   ├── ModularMonolith.Catalog.Contracts/ # ICatalogModule, ProductDto, Integration Events
│       │   └── ModularMonolith.Catalog/           # Domain, Application, Infrastructure, Endpoints
│       │
│       ├── Orders/
│       │   ├── ModularMonolith.Orders.Contracts/  # OrderPlacedIntegrationEvent, OrderDto
│       │   └── ModularMonolith.Orders/            # Domain, Application, Infrastructure, Endpoints
│       │
│       ├── Payments/
│       │   ├── ModularMonolith.Payments.Contracts/# PaymentCompletedIntegrationEvent, PaymentDto
│       │   └── ModularMonolith.Payments/          # Domain, Application, Infrastructure, Endpoints
│       │
│       └── Notifications/
│           └── ModularMonolith.Notifications/     # Pure event listener for cross-cutting notifications
│
└── tests/
    └── ModularMonolith.Tests/                   # Automated interaction verification test suite
```

---

## 🚀 Getting Started

### 1. Build the Solution
```bash
dotnet build -m:1 --disable-build-servers
```

### 2. Run the Verification Tests
To watch the full cross-module event cascade execute and pass all assertions in terminal:
```bash
dotnet run --project tests/ModularMonolith.Tests/ModularMonolith.Tests.csproj --no-build
```

### 3. Run the Web API
```bash
dotnet run --project src/Host/ModularMonolith.Api/ModularMonolith.Api.csproj
```
The API starts on `http://localhost:5123` (or the configured launch URL).

---

## 📡 REST API Walkthrough

### 1. List Initial Catalog Products
```bash
curl -X GET http://localhost:5123/api/catalog/products
```

Sample output:
```json
[
  {
    "id": "11111111-1111-1111-1111-111111111111",
    "name": "Mechanical Keyboard",
    "description": "RGB Mechanical Gaming Keyboard with tactile brown switches",
    "price": 129.99,
    "stockQuantity": 20
  }
]
```

### 2. Place an Order (Triggers Event Flow)
```bash
curl -X POST http://localhost:5123/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerEmail": "developer@example.com",
    "items": [
      {
        "productId": "11111111-1111-1111-1111-111111111111",
        "quantity": 2
      }
    ]
  }'
```

### 3. Verify Order Transition to `Paid`
```bash
curl -X GET http://localhost:5123/api/orders
```

### 4. Verify Automatic Payment Creation
```bash
curl -X GET http://localhost:5123/api/payments
```

### 5. Verify Notifications Triggered
```bash
curl -X GET http://localhost:5123/api/notifications
```

### 6. Inspect Live Event History Audit
```bash
curl -X GET http://localhost:5123/api/events/history
```

Returns the chronological record of events, payloads, and the exact list of handlers executed for each event!
