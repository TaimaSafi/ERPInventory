# ERPInventory

ERPInventory is an ASP.NET Core Web API for managing inventory across multiple warehouses.

The project implements the main workflows required by the assignment:

- Master-data management.
- Master-data CRUD with paging, search, and filtering support.
- Purchase receiving.
- Batch-level stock traceability.
- FIFO sales.
- Concurrent-sale protection.
- Warehouse stock transfers.
- Inventory reporting.
- Real-time stock notifications using SignalR.
- Soft delete and audit fields.
- Automated tests for critical inventory workflows.

The solution follows Clean Architecture while keeping the implementation practical and suitable for the assignment scope.

---

## Table of Contents

- [Project Overview](#project-overview)
- [Business Problem Interpretation and Solution Approach](#business-problem-interpretation-and-solution-approach)
- [Architecture](#architecture)
- [Architectural Decisions and Trade-offs](#architectural-decisions-and-trade-offs)
- [Assumptions](#assumptions)
- [Database Design](#database-design)
- [Database Indexes](#database-indexes)
- [API Endpoints](#api-endpoints)
- [Validation and Error Handling](#validation-and-error-handling)
- [Authentication and SignalR](#authentication-and-signalr)
- [Testing](#testing)
- [Local Setup](#local-setup)
- [Docker](#docker)
- [Migrations and Seed Data](#migrations-and-seed-data)
- [Submission Checklist](#submission-checklist)

---

## Project Overview

The system manages stock through inventory batches instead of storing only one total balance per product and warehouse.

Every received purchase line creates an `InventoryBatch`. Sales and transfers consume quantities from those batches using FIFO allocation and store allocation records that preserve the relationship between outgoing stock and its original purchase source.

This design allows the system to answer questions such as:

- How much stock is currently available per product and warehouse?
- Which supplier originally provided a sold quantity?
- Which purchase shipment did a sold quantity come from?
- Which batches were consumed by a sale?
- How much stock remains from a specific shipment?
- How much of Product X was sold from Supplier Y?
- What inventory movements occurred during a selected date range?
- Is the current quantity below the configured low-stock threshold?

---

## Business Problem Interpretation and Solution Approach

### 1. Tracking the Source of Sold Stock

#### Business interpretation

The client does not only need to know the total available quantity of a product.

Because the same product may be purchased from different suppliers at different dates and costs, every sold quantity must remain traceable to:

- The original purchase.
- The original purchase line.
- The original supplier.
- The warehouse where the stock was received.
- The original unit cost.
- The receipt date.

#### Implemented approach

Stock is represented as purchase batches:

```text
Purchase
  -> PurchaseLine
      -> InventoryBatch
```

Every `InventoryBatch` stores information such as:

- `ProductId`
- `WarehouseId`
- `SupplierId`
- `PurchaseLineId`
- `BatchNumber`
- `OriginalQuantity`
- `RemainingQuantity`
- `UnitCost`
- `ReceivedAt`

When a sale consumes stock, allocation records are created:

```text
Sale
  -> SaleLine
      -> StockAllocation
          -> InventoryBatch
```

Each `StockAllocation` links a sold quantity to the exact inventory batch from which it was taken.

Because each batch retains its original supplier and purchase information, the system can report:

- How much of a product was sold from a specific supplier.
- Which batches were consumed by a sale.
- Which sales consumed a specific batch.
- How much stock remains from a particular shipment.
- The original cost of the sold quantities.

#### FIFO policy

The default allocation policy is FIFO.

Available inventory batches are ordered by:

```text
ReceivedAt ascending, then Id ascending
```

The oldest available batch is consumed first.

Using `Id` as a secondary ordering field makes allocation deterministic when two batches have the same receipt timestamp.

---

### 2. Concurrent Sales and Stock Accuracy

#### Business interpretation

A normal application-level operation such as:

```text
Read available quantity
Then subtract the requested quantity
```

is not sufficient.

Two users may read the same quantity at the same time and both try to sell it. Without database-level protection, this can cause:

- Negative stock.
- The same stock being sold more than once.
- Customers being promised unavailable products.

#### Implemented approach

Each sale is executed inside a database transaction.

The sale workflow is:

```text
Sale
  -> SaleLines
  -> FIFO batch selection
  -> Atomic batch deductions
  -> StockAllocations
  -> Commit
```

Each batch deduction uses an atomic conditional update.

Conceptually:

```text
Update the batch only when RemainingQuantity is still greater than
or equal to the requested deduction.
```

The affected-row count is checked after every update.

If another transaction consumes the same stock first, the update affects zero rows. The operation then fails with an inventory concurrency conflict instead of producing negative stock.

The implementation combines:

- Database transactions.
- FIFO allocation.
- Atomic conditional database updates.
- `affectedRows` validation.
- `RowVersion` optimistic concurrency support on `InventoryBatch`.

The atomic update and affected-row check are the main runtime protection because the quantity condition is evaluated directly by SQL Server.

#### Result

Under concurrent requests:

- Stock cannot become negative.
- The same quantity cannot be sold twice.
- Only requests that successfully reserve the required stock are committed.
- Competing requests fail safely with a meaningful error response.

A concurrency test is included to simulate two operations competing for the same limited stock.

---

### 3. Stock Transfers Between Warehouses

#### Business interpretation

A transfer must be treated as one trusted business operation, not as two unrelated manual operations.

The source deduction and destination receipt must remain consistent.

The system must not end in one of these states:

- The source warehouse shows stock as sent, but the destination did not receive it.
- The destination warehouse shows received stock without a source deduction.
- A repeated request creates the same transfer twice.

#### Implemented approach

A transfer is represented as:

```text
StockTransfer
  -> StockTransferLine
      -> StockTransferAllocation
          -> SourceInventoryBatch
          -> DestinationInventoryBatch
```

The transfer produces two movement directions:

- `TransferOut` from the source warehouse.
- `TransferIn` into the destination warehouse.

Stock is deducted from source batches using FIFO.

For every consumed source batch, a destination batch is created while preserving the original stock information, including:

- Product.
- Supplier source.
- Unit cost.
- Source-batch relationship.
- Transfer-allocation relationship.

#### Atomic consistency

Both sides of the transfer are executed inside one SQL Server transaction:

1. Validate source and destination warehouses.
2. Validate products and requested quantities.
3. Select source batches using FIFO.
4. Deduct source quantities using atomic conditional updates.
5. Create transfer allocations.
6. Create destination batches.
7. Save the transfer.
8. Commit the transaction.

If any step fails, the entire transaction is rolled back.

This guarantees that only one side of a transfer cannot be persisted.

#### Network retries

The transfer supports an `IdempotencyKey`.

If a client repeats the same request because of a timeout or temporary network failure, the idempotency key prevents the same logical transfer from being created more than once.

#### Scope assumption

The current implementation assumes that all warehouses use one central SQL Server database.

This allows the source deduction and destination receipt to be committed atomically.

If warehouses used independent databases, the transfer process would require:

- States such as `Pending`, `Dispatched`, and `Received`.
- An outbox pattern.
- Idempotent receiving commands.
- Retry handling.
- Eventual consistency.
- Reconciliation processes.

---

### 4. Real-Time Visibility

#### Business interpretation

Managers need inventory changes to appear without manually refreshing the page.

They also need a notification when a product quantity reaches or falls below its configured threshold.

#### Implemented approach

SignalR is used for server-to-client notifications.

The Application layer depends on the abstraction:

```csharp
IInventoryRealtimeNotifier
```

The API layer provides the actual SignalR implementation:

```csharp
SignalRInventoryRealtimeNotifier
```

This keeps the Application layer independent from SignalR and the API project.

Inventory handlers publish an `InventoryStockChange` after the related database transaction succeeds.

The SignalR implementation enriches the change with information such as:

- Product name.
- SKU.
- Current warehouse quantity.
- Low-stock threshold.
- Movement type.
- Occurrence date.

#### SignalR events

The following events are published:

```text
StockChanged
LowStockAlert
```

`StockChanged` is published when inventory changes because of:

- Purchase receipt.
- Sale.
- Transfer out.
- Transfer in.
- Adjustment.
- Return.

`LowStockAlert` is published when an outbound movement leaves the warehouse quantity at or below the configured threshold.

#### Transaction ordering

Notifications are sent only after the inventory transaction succeeds.

This prevents clients from receiving an update for an operation that was rolled back.

#### Delivery trade-off

SignalR delivery is treated as a secondary concern.

If notification delivery fails after the inventory transaction has committed:

- The inventory operation remains successful.
- The exception is logged.
- The purchase, sale, or transfer is not rolled back.

Clients that reconnect should reload the current stock state through the API.

#### Current routing

The current implementation broadcasts updates to authenticated connected clients and includes `WarehouseId` in the payload.

Clients can filter updates by warehouse.

A future extension could use SignalR groups such as:

```text
warehouse:{warehouseId}
```

to send updates only to clients subscribed to the affected warehouse.

---

### 5. Reporting

#### Business interpretation

The client needs both current inventory visibility and historical movement analysis.

Reports must support filtering by:

- Warehouse.
- Supplier.
- Product.
- Product category.
- Date range.

The queries should continue to perform efficiently as the database grows.

#### Implemented approach

The project provides the following reports.

##### StockOnHand

Returns the current quantity per product and warehouse.

The quantity is calculated from the sum of inventory-batch remaining quantities.

##### InventoryMovements

Returns inventory movement history, including:

- Purchase receipts.
- Sales.
- Transfer out.
- Transfer in.
- Other supported movement types.

##### InventorySummary

Returns summarized values such as:

- Total inbound quantity.
- Total outbound quantity.
- Net movement.
- Current on-hand stock.

#### Date-range behavior

`DateTo` is interpreted as the full selected day.

The implementation uses an exclusive upper bound based on the next day:

```text
OccurredAt >= DateFrom
OccurredAt < DateTo + 1 day
```

This prevents movements that occurred later during the selected end date from being excluded.

#### Query performance

Reporting queries use:

- `AsNoTracking()` for read-only queries.
- Database-side filtering.
- Database-side grouping and aggregation.
- DTO projections.
- Purpose-built indexes.
- Enum values instead of free-text movement types.

---

## Architecture

The solution follows this dependency direction:

```text
Domain
Application      -> Domain
Infrastructure   -> Application + Domain
API              -> Application + Infrastructure
Tests            -> Application + Domain + Infrastructure
```

### Projects

| Project | Responsibility |
| --- | --- |
| `ERPInventory.Domain` | Domain entities, enums, base models, result types, and shared business concepts. |
| `ERPInventory.Application` | Use cases, MediatR handlers, validators, DTOs, and abstractions. |
| `ERPInventory.Infrastructure` | EF Core DbContext, entity configurations, migrations, seeding, and database implementations. |
| `ERPInventory.API` | Controllers, middleware, authentication, SignalR, Swagger, health checks, and dependency injection. |
| `ERPInventory.Tests` | Unit and workflow tests for critical inventory behavior. |

### Domain layer

The Domain project contains the business entities and shared domain concepts.

It does not depend on the Application, Infrastructure, or API projects.

### Application layer

The Application project contains:

- Commands.
- Queries.
- MediatR handlers.
- FluentValidation validators.
- Application DTOs.
- Persistence abstractions.
- Real-time notification abstractions.

Examples:

```text
IAppDbContext
IInventoryRealtimeNotifier
```

### Infrastructure layer

The Infrastructure project contains:

- `AppDbContext`.
- EF Core entity configurations.
- SQL Server configuration.
- Migrations.
- Seed data.
- Persistence implementations.

Infrastructure depends on Application because it implements Application abstractions.

### API layer

The API project contains:

- Controllers.
- Middleware.
- JWT authentication.
- Authorization.
- Swagger.
- SignalR hubs.
- SignalR notifier implementation.
- Health checks.
- Dependency-injection composition.

### Persistence abstraction

Application depends on:

```csharp
IAppDbContext
```

Infrastructure provides:

```csharp
AppDbContext : DbContext, IAppDbContext
```

This prevents the Application project from depending directly on Infrastructure.

---

## Architectural Decisions and Trade-offs

### Inventory batches instead of one stock-balance row

Using inventory batches adds more tables and allocation logic.

The benefit is support for:

- Supplier traceability.
- Purchase-shipment traceability.
- FIFO.
- Batch-level remaining quantities.
- Cost tracking.
- Historical reporting.

A single stock-balance value would be simpler but would not satisfy the source-tracking requirement.

### Stock allocations

Allocations connect outgoing quantities to source batches.

This requires additional storage and writes, but makes source reporting reliable and avoids reconstructing relationships later.

### Atomic database updates

Conditional database updates are more explicit than modifying tracked entities and calling `SaveChangesAsync`.

The benefit is stronger overselling protection because SQL Server evaluates the quantity condition atomically.

### RowVersion

`RowVersion` is configured on inventory batches for optimistic concurrency support.

The atomic update and affected-row check remain the primary inventory-quantity protection.

### Centralized atomic transfers

A single transaction guarantees consistency between the source and destination warehouses.

The trade-off is that this design assumes one central database.

A distributed warehouse environment would require messaging and eventual consistency.

### SignalR as best-effort delivery

Inventory transactions do not fail because of a real-time notification failure.

The trade-off is that disconnected clients must reload current inventory after reconnecting.

A future implementation could use an outbox and background publisher for guaranteed notification retries.

### Product-level low-stock threshold

The low-stock threshold is configured at product level and evaluated separately per warehouse.

This is simple, but does not support a different threshold for the same product in every warehouse.

A future version could add:

```text
WarehouseProductSettings
```

### Application abstraction over SignalR

The Application layer depends on `IInventoryRealtimeNotifier`, not directly on SignalR.

This improves testability and maintains Clean Architecture boundaries.

### Soft delete using IsValid

The project uses `IsValid` for logical deletion:

```text
IsValid = true  -> active record
IsValid = false -> soft-deleted record
```

Soft delete preserves historical relationships but requires query filters and filtered unique indexes.

### Action-based routes

The current API uses:

```text
/api/erp/[controller]/[action]
```

This keeps the API consistent with the existing project structure.

A public production API could instead use resource-oriented routes such as:

```text
POST /api/sales
POST /api/purchases/receipts
POST /api/stock-transfers
```

---

## Assumptions

The following assumptions were made:

- All warehouses use one central SQL Server database.
- FIFO is the default stock-allocation policy.
- A purchase is considered received when the receive endpoint succeeds.
- A transfer is immediate and atomic in the current implementation.
- Physically delayed transfers are outside the current scope.
- Delayed transfers could later use `Dispatched` and `Received` states.
- Transfer requests may be retried after a timeout, so idempotency is supported.
- `LowStockThreshold` is configured at product level.
- The threshold is evaluated independently per warehouse.
- Quantities use decimal values to support count, weight, or volume.
- SignalR delivery is best-effort.
- Deleted records remain stored for historical relationships.
- `IsValid = false` represents a soft-deleted record.
- JWT authentication protects API operations and SignalR.
- SQL Server is the source of truth for stock quantities.
- Dates should use a consistent time strategy, preferably UTC.

---

## Database Design

### Main entities

```text
Warehouse
Supplier
ProductCategory
Product

Purchase
PurchaseLine
InventoryBatch

Sale
SaleLine
StockAllocation

StockTransfer
StockTransferLine
StockTransferAllocation
```

### Purchase stock creation

```text
Purchase
  -> PurchaseLine
      -> InventoryBatch
```

### Sale stock consumption

```text
Sale
  -> SaleLine
      -> StockAllocation
          -> InventoryBatch
```

One sale line may consume quantities from several inventory batches.

### Transfer stock movement

```text
StockTransfer
  -> StockTransferLine
      -> StockTransferAllocation
          -> SourceInventoryBatch
          -> DestinationInventoryBatch
```

The transfer allocation preserves the relationship between source and destination batches.

### Audit fields

Relevant entities contain audit fields such as:

```text
CreatedBy
CreatedAt
ModifiedBy
ModifiedAt
```

### Soft delete

Relevant entities use:

```text
IsValid
```

Soft-deleted records remain stored but are excluded from normal queries through query filters.

### Important data rules

- Quantities must be greater than zero.
- Remaining batch quantity cannot be negative.
- Remaining batch quantity cannot exceed original quantity.
- Source and destination warehouses must be different.
- Warehouse codes are unique among active warehouses.
- Supplier codes are unique among active suppliers.
- Product SKUs are unique among active products.
- Category names are unique among active categories.
- Purchase references are unique among active purchases.
- Sale references are unique among active sales.
- Transfer references are unique among active transfers.
- Duplicate product lines are rejected when they would create ambiguous allocations.
- Transfer idempotency keys are unique.

---

## Database Indexes

The following indexes support uniqueness, FIFO allocation, traceability, filtering, and reporting.

The list should remain synchronized with the EF Core configurations and migrations.

### Warehouses

| Index | Purpose |
| --- | --- |
| `Code` unique, filtered by `[IsValid] = 1` | Prevents duplicate active warehouse codes while allowing historical soft-deleted rows. |

### Suppliers

| Index | Purpose |
| --- | --- |
| `Code` unique, filtered by `[IsValid] = 1` | Prevents duplicate active supplier codes. |

### Product categories

| Index | Purpose |
| --- | --- |
| `Name` unique, filtered by `[IsValid] = 1` | Prevents duplicate active category names. |

### Products

| Index | Purpose |
| --- | --- |
| `Sku` unique, filtered by `[IsValid] = 1` | Prevents duplicate active SKUs. |
| `ProductCategoryId` | Supports category filtering in products and reports. |

### Purchases

| Index | Purpose |
| --- | --- |
| `Reference` unique, filtered by `[IsValid] = 1` | Prevents duplicate active purchase references. |
| `(WarehouseId, ReceivedAt)` | Supports warehouse and receipt-date filtering. |
| `(SupplierId, ReceivedAt)` | Supports supplier and date filtering. |

### Purchase lines

| Index | Purpose |
| --- | --- |
| `(PurchaseId, ProductId)` | Supports loading and reporting products belonging to a purchase. |

### Inventory batches

| Index | Purpose |
| --- | --- |
| `BatchNumber` unique | Ensures that every batch has a unique identifier. |
| `(WarehouseId, ProductId, ReceivedAt)` | Supports FIFO allocation and stock reporting. |
| `(SupplierId, ProductId, ReceivedAt)` | Supports supplier traceability and supplier-based reports. |

### Sales

| Index | Purpose |
| --- | --- |
| `Reference` unique, filtered by `[IsValid] = 1` | Prevents duplicate active sale references. |
| `(WarehouseId, SoldAt)` | Supports sales reporting by warehouse and date. |

### Sale lines

| Index | Purpose |
| --- | --- |
| `(SaleId, ProductId)` | Supports loading and reporting products sold in a sale. |

### Stock allocations

| Index | Purpose |
| --- | --- |
| `(SaleLineId, InventoryBatchId)` unique | Prevents duplicate allocation rows for the same sale line and batch. |
| `InventoryBatchId` | Supports tracing a batch to the sale lines that consumed it. |

### Stock transfers

| Index | Purpose |
| --- | --- |
| `Reference` unique, filtered by `[IsValid] = 1` | Prevents duplicate active transfer references. |
| `IdempotencyKey` unique | Prevents retry requests from creating duplicate transfers. |
| `(SourceWarehouseId, CreatedAt)` | Supports transfer-out reporting. |
| `(DestinationWarehouseId, CreatedAt)` | Supports transfer-in reporting. |

### Stock transfer lines

| Index | Purpose |
| --- | --- |
| `(StockTransferId, ProductId)` unique | Prevents duplicate product lines in one transfer. |

### Stock transfer allocations

| Index | Purpose |
| --- | --- |
| `(StockTransferLineId, SourceInventoryBatchId)` unique | Prevents duplicate source-batch allocations. |
| `DestinationInventoryBatchId` | Supports tracing destination batches back to transfers. |

---

## API Endpoints

The current inventory endpoints use:

```text
/api/erp/[controller]/[action]
```

Swagger contains the complete endpoint documentation and request schemas.

### Master data

Master-data controllers provide operations such as:

- `GetAll`
- `GetDetails`
- `Add`
- `Update`
- `Delete`

Controllers include:

```text
WarehouseController
SupplierController
ProductCategoryController
ProductController
```

The `GetAll` endpoints are designed around the shared request models used in the project, including:

- Pagination.
- Free-text search through `Query`.
- Structured filtering through filter criteria when the endpoint supports it.

Examples:

```text
GET    /api/erp/Warehouse/GetAll
GET    /api/erp/Warehouse/GetDetails
POST   /api/erp/Warehouse/Add
PUT    /api/erp/Warehouse/Update
DELETE /api/erp/Warehouse/Delete
```

### Purchase receiving

```text
POST /api/erp/Purchases/Receive
```

### Sales

```text
POST /api/erp/Sales/Create
```

### Stock transfers

```text
POST /api/erp/StockTransfers/Create
```

### Reports

```text
GET /api/erp/Reports/StockOnHand
GET /api/erp/Reports/InventoryMovements
GET /api/erp/Reports/InventorySummary
```

The report endpoints support the relevant filters for:

- Warehouse.
- Supplier.
- Product.
- Product category.
- Date range.

### Dashboard authentication

Dashboard routes use:

```text
/api/Dashboard/[controller]/[action]
```

Examples:

```text
POST /api/Dashboard/DashboardAuth/Login
GET  /api/Dashboard/DashboardUser/GetAllUser
```

---

## Validation and Error Handling

### FluentValidation

FluentValidation handles structural validation such as:

- Required values.
- Maximum string lengths.
- Positive quantities.
- Required line collections.
- Duplicate product lines.
- Valid dates.
- Source and destination requirements.
- Basic request-shape validation before business rules run.

### Business validation

Handlers perform business validation such as:

- Warehouse existence.
- Supplier existence.
- Product existence.
- Category existence.
- Sufficient stock.
- Duplicate references.
- Transfer warehouse rules.
- Concurrency conflicts.
- Idempotency checks.
- Soft-deleted entities being treated as non-existent to the user.

### HTTP status codes

The API returns appropriate status codes such as:

- `200 OK`
- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`
- `500 Internal Server Error`

Errors use a consistent response format with meaningful codes and messages.

---

## Authentication and SignalR

JWT bearer authentication is configured in the API.

### SignalR hub

The inventory hub is available at:

```text
/hubs/inventory
```

The hub is protected with:

```csharp
[Authorize]
```

Only authenticated clients can receive inventory events.

The current implementation broadcasts inventory events to authenticated connected clients and includes the affected `WarehouseId` in the payload.

This matches the current assignment scope while still allowing the client application to react only to the warehouse it is viewing.

### SignalR authentication

The JWT can be passed during the SignalR connection through:

```text
access_token
```

### SignalR events

```text
StockChanged
LowStockAlert
```

### SignalR payload

The stock-update payload contains:

- `WarehouseId`
- `ProductId`
- `ProductName`
- `Sku`
- `QuantityChange`
- `CurrentQuantity`
- `LowStockThreshold`
- `IsLowStock`
- `MovementType`
- `OccurredAt`

### Movement types

Movement types use:

```csharp
InventoryMovementType
```

Supported values include:

```text
PurchaseReceipt
Sale
TransferOut
TransferIn
Adjustment
Return
```

---

## Testing

The project uses xUnit.

Run all tests:

```bash
dotnet test ERPInventory.API.sln
```

Tests cover:

- Purchase receiving.
- Inventory-batch creation.
- FIFO sale allocation.
- Allocation across multiple batches.
- Insufficient-stock handling.
- Concurrent-sale protection.
- Stock transfers.
- Destination-batch creation.
- Reporting.
- FluentValidation rules.
- Real-time notifier invocation where applicable.

In practice, the test suite mixes:

- Unit-style validation and handler tests for business rules.
- Workflow/integration-style tests for inventory scenarios that involve persistence behavior, allocations, and transaction boundaries.

### Concurrency test

At least one test simulates concurrent operations competing for the same limited stock.

The expected behavior is:

- Stock never becomes negative.
- The same stock is not consumed twice.
- Only the request that successfully reserves the stock is committed.
- The competing request fails safely.

Concurrency tests should use SQL Server or a relational provider that accurately supports transactions and concurrent updates rather than relying only on EF Core InMemory behavior.

---

## Local Setup

### Requirements

Install:

- .NET SDK 10.
- SQL Server or SQL Server LocalDB.
- Visual Studio, Rider, or VS Code.

### Connection string

The default local connection string is located in:

```text
ERPInventory.API/appsettings.json
```

Example:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\ProjectModels;Database=ERPInventoryDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Update it if your SQL Server instance is different.

### Restore dependencies

```bash
dotnet restore
```

### Build

```bash
dotnet build ERPInventory.API.sln
```

### Apply migrations

```bash
dotnet ef database update --project ERPInventory.Infrastructure --startup-project ERPInventory.API
```

### Run the API

```bash
dotnet run --project ERPInventory.API
```

### Run tests

```bash
dotnet test ERPInventory.API.sln
```

### Health check

```text
GET /health
```

The health endpoint is accessible without JWT authentication.

### Swagger

Swagger is enabled in Development.

It can also be enabled using:

```json
{
  "Swagger": {
    "Enabled": true
  }
}
```

### HTTPS redirection

HTTPS redirection is configuration-driven:

```json
{
  "Https": {
    "UseRedirection": true
  }
}
```

---

## Docker

The repository includes:

- `Dockerfile`
- `docker-compose.yml`
- `.dockerignore`
- `.env.example`

Docker runs the API and SQL Server locally.

### Requirements

Install and start Docker Desktop.

Verify Docker:

```bash
docker --version
docker compose version
```

### Environment file

Create `.env` from `.env.example`.

Git Bash:

```bash
cp .env.example .env
```

PowerShell:

```powershell
Copy-Item .env.example .env
```

The file should contain:

```env
SA_PASSWORD=ERPInventory_StrongPassword123!
```

The SQL Server password must contain:

- Uppercase letters.
- Lowercase letters.
- A number.
- A special character.
- At least eight characters.

The `.env` file is excluded from Git.

### Run with Docker Compose

From the repository root:

```bash
docker compose up --build
```

Run in the background:

```bash
docker compose up --build -d
```

Docker Compose will:

1. Build the API image.
2. Start SQL Server 2022.
3. Wait until SQL Server is healthy.
4. Start the API.
5. Apply pending migrations when enabled.
6. Run the seed-data process.

### Application URLs

API:

```text
http://localhost:8080
```

Swagger:

```text
http://localhost:8080/swagger
```

Health check:

```text
http://localhost:8080/health
```

### Docker connection string

Inside Docker, the API connects using:

```text
Server=db,1433;Database=ERPInventoryDb;User Id=sa;Password=<password>;TrustServerCertificate=True;Connection Timeout=60
```

The server name is `db` because it is the Docker Compose service name.

The API enables SQL Server retry-on-failure in EF Core. This helps the API handle short transient connection failures while the SQL Server container is still becoming ready.

Do not use:

```text
Server=localhost,1433
```

inside the API container.

### Check services

```bash
docker compose ps
```

### View logs

All logs:

```bash
docker compose logs -f
```

API logs:

```bash
docker compose logs -f api
```

Database logs:

```bash
docker compose logs -f db
```

### Stop containers

Stop containers while keeping database data:

```bash
docker compose down
```

### Reset the database

Stop containers and delete the database volume:

```bash
docker compose down -v
```

Then start again:

```bash
docker compose up --build
```

Warning: `docker compose down -v` permanently deletes the local Docker database.

### Common issues

#### Docker command not found

```text
docker: command not found
```

Install Docker Desktop, start it, and reopen the terminal.

#### SQL Server password rejected

Use a strong password such as:

```env
SA_PASSWORD=ERPInventory_StrongPassword123!
```

#### Port 8080 already in use

Change:

```yaml
ports:
  - "8080:8080"
```

to:

```yaml
ports:
  - "8090:8080"
```

The API will then be available at:

```text
http://localhost:8090
```

#### Swagger does not open

Ensure Docker Compose sets:

```yaml
ASPNETCORE_ENVIRONMENT: Development
Swagger__Enabled: "true"
```

#### API cannot connect to SQL Server

Check:

```bash
docker compose ps
docker compose logs db
docker compose logs api
```

Ensure the connection string uses:

```text
Server=db,1433
```

---

## Migrations and Seed Data

EF Core migrations are stored in:

```text
ERPInventory.Infrastructure/Migrations
```

Apply migrations manually:

```bash
dotnet ef database update --project ERPInventory.Infrastructure --startup-project ERPInventory.API
```

The API can apply pending migrations on startup when:

```json
{
  "Database": {
    "ApplyMigrations": true
  }
}
```

Inside Docker, migrations are enabled through:

```yaml
Database__ApplyMigrations: "true"
```

Seed data is handled by the Infrastructure project and runs after the migration process.

Seed data includes relevant master data such as:

- Warehouses.
- Suppliers.
- Product categories.
- Products.

This gives the project a ready-to-run baseline for demonstrating the inventory workflows required by the assignment.

---

## Environment Files and Git

The repository includes:

```text
.env.example
```

The local secrets file is excluded:

```text
.env
```

The `.gitignore` contains:

```gitignore
.env
!.env.example
```

Never commit:

- Real passwords.
- Production connection strings.
- JWT secrets.
- Private keys.
- Sensitive environment variables.

---

## Submission Checklist

Before submitting the repository, run:

```bash
dotnet restore
dotnet build ERPInventory.API.sln
dotnet test ERPInventory.API.sln
```

For Docker:

```bash
docker compose config
docker compose up --build
docker compose ps
```

Verify:

```text
http://localhost:8080/health
http://localhost:8080/swagger
```

Also verify that:

- Migrations are included.
- Seed data runs successfully.
- The database can start from a clean environment.
- The API runs without manual code changes.
- Swagger documents the endpoints.
- Inventory controllers are visible in Swagger.
- The concurrency test passes.
- Stock cannot become negative.
- Transfers roll back completely when an operation fails.
- SignalR notifications are sent after successful commits.
- Low-stock alerts are evaluated per warehouse even though the threshold itself is defined on the product.
- `.env` is not committed.
- `.env.example` is committed.
- Documented indexes exist in EF Core configurations and migrations.
- Documented features exist in the code.

The project is intended to be pushed to a public GitHub repository and run locally.

Cloud hosting is not required for this assignment.
