# SupplyGrid 360

Production-grade warehouse inventory and supply chain management API built with **.NET 8 Minimal APIs**, **Entity Framework Core 8**, **SQL Server 2022**, **Redis**, and **Docker**.

---

## 1. Architecture Overview

The solution follows a clean, layered architecture with strict dependency direction (`Api -> Application -> Domain`, `Infrastructure -> Application -> Domain`):

```text
SupplyGrid360.sln
├── src/
│   ├── SupplyGrid360.Domain/          # Entities, enums, domain exceptions, PO state machine
│   ├── SupplyGrid360.Application/     # Service contracts & implementations, DTOs, FluentValidation validators
│   ├── SupplyGrid360.Infrastructure/  # AppDbContext, EF configurations & migrations, Redis cache, JWT/PBKDF2, BackgroundService
│   └── SupplyGrid360.Api/             # Minimal API route groups, ValidationFilter, GlobalExceptionHandler, Swagger, Dockerfile
└── tests/
    └── SupplyGrid360.UnitTests/       # xUnit tests for concurrency, PO transitions, cache invalidation, and low-stock worker
```

### Key Design Decisions
- **Minimal APIs with `MapGroup` & `TypedResults`**: Endpoints are grouped under `/api/v1/*` with strongly typed HTTP results (`Ok<T>`, `Created<T>`, `NoContent`), explicit OpenAPI metadata, and a generic `ValidationFilter<TRequest>` powered by FluentValidation.
- **Global Exception Handling (`IExceptionHandler`)**: `GlobalExceptionHandler` translates `DbUpdateConcurrencyException`, `EntityNotFoundException`, `DuplicateEntityException`, `InsufficientStockException`, `InvalidStateTransitionException`, and `UnauthorizedAccessException` into consistent RFC 7807 `ProblemDetails` payloads with `errorCode` and `traceId`.
- **Relational Integrity & Resilience**: EF Core 8 uses SQL Server retry-on-failure (`EnableRetryOnFailure`), `decimal(18,4)` precision for monetary columns, string-persisted enums for query readability, and `ExecuteInTransactionAsync` for atomic multi-table updates.

---

## 2. Caching & Invalidation Strategy

Stock lookups (`GET /api/v1/inventory/{warehouseId}/{sku}`) use the **Cache-Aside** pattern backed by Redis (`IDistributedCache`):

1. **Key Structure & TTL**:
   - Key: `stock:{warehouseId}:{SKU}` (SKU normalized to uppercase).
   - TTL: **5 minutes** (`AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)`).
2. **Response Header Observability**:
   - Cache hit returns `X-Cache: HIT` directly from Redis without querying SQL Server.
   - Cache miss returns `X-Cache: MISS`, queries SQL Server, and populates Redis.
3. **Immediate Write-Through Invalidation**:
   - On `POST /api/v1/inventory/adjust`, `RedisStockCacheService.InvalidateStockAsync` removes `stock:{warehouseId}:{SKU}` **immediately after** the database transaction commits.
   - On `PATCH /api/v1/purchase-orders/{id}/status` transitioning to `Received`, cache keys for **every line item** in the purchase order are invalidated after commit.
   - If a database mutation fails (e.g., validation or concurrency conflict), cache invalidation is skipped.

---

## 3. Concurrency Handling

Concurrent inventory mutations are protected by **optimistic concurrency control**:

- `InventoryItem.RowVersion` is configured as a SQL Server `rowversion` concurrency token (`.IsRowVersion()`).
- Callers reading `GET /api/v1/inventory/{warehouseId}/{sku}` receive the Base64-encoded `rowVersion`.
- Callers can pass `rowVersion` in `POST /api/v1/inventory/adjust`; `InventoryService` assigns it to `OriginalValue` before committing. Even without a client-supplied token, EF Core checks `RowVersion` between read and `UPDATE`.
- If a concurrent transaction modified the row first, EF Core throws `DbUpdateConcurrencyException`, which `GlobalExceptionHandler` maps to **`409 Conflict`** (`ProblemDetails` with `errorCode: "concurrency_conflict"`).
- All `Outbound` mutations enforce `QuantityOnHand - ReservedQuantity >= outboundQty` inside the domain entity before persisting.

---

## 4. Purchase Order Lifecycle & Automated Reorder Alerts

- **PO State Machine (`PurchaseOrderStateMachine`)**:
  - Allowed forward path: `Draft -> Submitted -> Dispatched -> Received`
  - Cancellation allowed before receipt: `Draft | Submitted | Dispatched -> Cancelled`
  - Terminal states: `Received`, `Cancelled`
- **Atomic Receipt (`Received`)**:
  - Increments `InventoryItem.QuantityOnHand` (creating the item if not yet stocked in that warehouse).
  - Writes `Inbound` `StockTransaction` audit records referencing the PO `OrderNumber`.
  - Marks matching `Open`/`Acknowledged` `ReorderAlert` records as `Resolved`.
  - Invalidates Redis keys for all received SKUs.
- **Background Worker (`LowStockMonitorWorker`)**:
  - Executes every **60 seconds**, scanning active warehouses for items where `(QuantityOnHand - ReservedQuantity) <= Product.ReorderThreshold` that do not already have an active (`Open` or `Acknowledged`) alert.
  - Creates a `ReorderAlert` and logs a structured warning.

---

## 5. Getting Started with Docker Compose

### Prerequisites
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (with Docker Compose v2)

### Run the Full Stack
From the repository root:

```bash
docker compose up --build
```

Docker Compose will:
1. Start **SQL Server 2022** (`localhost:1433`) and wait until healthy.
2. Start **Redis 7 Alpine** (`localhost:6379`) and wait until healthy.
3. Build and start **SupplyGrid360.Api** (`localhost:8080`) in `Development` mode, automatically applying EF Core migrations and seeding initial data.

### Verify Health & Swagger UI
- Health check (SQL Server + Redis): `http://localhost:8080/health`
- Swagger UI (with JWT Bearer support): `http://localhost:8080/swagger`

### Stop & Clean Up
```bash
docker compose down -v
```

---

## 6. Seeded Credentials & Data (`Development` Mode)

### Default Users
| Email | Password | Role |
|---|---|---|
| `admin@supplygrid360.io` | `Admin@123!` | `Admin` |
| `manager@supplygrid360.io` | `Manager@123!` | `WarehouseManager` |
| `viewer@supplygrid360.io` | `Viewer@123!` | `Viewer` |

### Seeded Domain Data
- **2 Warehouses**: `WH-EAST-01` (Newark, NJ), `WH-WEST-02` (Oakland, CA)
- **10 Products**: `SKU-IND-101` through `SKU-IND-110`
- **2 Suppliers**: `Apex Industrial Supply`, `Global Freight Logistics`
- **Initial Stock Levels**: 16 inventory items across both warehouses, including **2 items below `ReorderThreshold`** (`WH-EAST-01 / SKU-IND-102` and `WH-WEST-02 / SKU-IND-104`) that trigger `LowStockMonitorWorker` reorder alerts immediately on startup.

---

## 7. API Endpoints Summary

| Group | Method & Path | Description | Min Role |
|---|---|---|---|
| **Auth** | `POST /api/v1/auth/login` | Authenticate & receive signed JWT | Anonymous |
| **Warehouses** | `GET /api/v1/warehouses` | Paginated & filtered warehouse list | `Viewer` |
| | `GET /api/v1/warehouses/{id}` | Get warehouse by ID | `Viewer` |
| | `POST /api/v1/warehouses` | Create warehouse | `WarehouseManager` |
| | `PUT /api/v1/warehouses/{id}` | Update warehouse | `WarehouseManager` |
| | `DELETE /api/v1/warehouses/{id}` | Delete warehouse | `Admin` |
| **Products** | `GET /api/v1/products` | Paginated & filtered product catalog | `Viewer` |
| | `GET /api/v1/products/{id}` | Get product by ID | `Viewer` |
| | `POST /api/v1/products` | Create product SKU | `WarehouseManager` |
| | `PUT /api/v1/products/{id}` | Update product | `WarehouseManager` |
| | `DELETE /api/v1/products/{id}` | Delete product | `Admin` |
| **Suppliers** | `GET /api/v1/suppliers` | List suppliers | `Viewer` |
| | `GET /api/v1/suppliers/{id}` | Get supplier by ID | `Viewer` |
| | `POST /api/v1/suppliers` | Create supplier | `WarehouseManager` |
| **Inventory** | `GET /api/v1/inventory/{warehouseId}/{sku}` | Redis cache-aside stock lookup (`X-Cache: HIT\|MISS`) | `Viewer` |
| | `POST /api/v1/inventory/adjust` | Adjust stock (`Inbound`/`Outbound`/`Adjustment`/`Reservation`) | `WarehouseManager` |
| | `GET /api/v1/inventory/{warehouseId}/transactions` | Paginated stock audit log | `Viewer` |
| **Purchase Orders** | `GET /api/v1/purchase-orders` | List purchase orders | `Viewer` |
| | `GET /api/v1/purchase-orders/{id}` | Get purchase order by ID | `Viewer` |
| | `POST /api/v1/purchase-orders` | Create `Draft` purchase order | `WarehouseManager` |
| | `PATCH /api/v1/purchase-orders/{id}/status` | Transition PO status | `WarehouseManager` |
| **Alerts** | `GET /api/v1/alerts` | List active reorder alerts | `Viewer` |
| | `PATCH /api/v1/alerts/{id}/acknowledge` | Acknowledge reorder alert | `WarehouseManager` |
| **Health** | `GET /health` | SQL Server & Redis connectivity check | Anonymous |

---

## 8. Running Locally Without Docker (.NET 8 SDK)

```bash
dotnet restore SupplyGrid360.sln
dotnet build SupplyGrid360.sln
dotnet test SupplyGrid360.sln
dotnet run --project src/SupplyGrid360.Api
```
