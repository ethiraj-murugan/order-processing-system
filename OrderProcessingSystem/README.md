# Order Processing System

A production-grade E-commerce Order Processing REST API built with **.NET 8** and **C#**, following **SOLID principles**, clean architecture, and enterprise engineering standards.

---

## Tech Stack

- **.NET 8 / ASP.NET Core** — Web API framework
- **C#** — Primary language
- **xUnit + Moq** — Unit testing
- **Swagger / OpenAPI** — API documentation
- **IHostedService** — Background job for order processing

---

## Architecture

```
OrderProcessingSystem/
├── src/
│   └── OrderProcessing.API/
│       ├── Controllers/       # HTTP endpoints
│       ├── Services/          # Business logic
│       ├── Data/              # Repository (in-memory)
│       ├── Models/            # Domain models
│       ├── DTOs/              # Request/Response contracts
│       ├── BackgroundServices/# Periodic order processing job
│       └── Middleware/        # Global exception handling
└── tests/
    └── OrderProcessing.Tests/
        └── Services/          # Unit tests
```

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| `POST` | `/api/orders` | Create a new order |
| `GET` | `/api/orders/{id}` | Get order by ID |
| `GET` | `/api/orders?status=PENDING` | Get all orders (optional filter) |
| `PUT` | `/api/orders/{id}/status` | Update order status |
| `DELETE` | `/api/orders/{id}` | Cancel order (PENDING only) |

---

## Order Status Flow

```
PENDING → PROCESSING → SHIPPED → DELIVERED
   ↓
CANCELLED (only from PENDING)
```

**Background Job:** Every 5 minutes, all PENDING orders are automatically moved to PROCESSING.

---

## Getting Started

### Prerequisites
- .NET 8 SDK

### Run the API

```bash
cd src/OrderProcessing.API
dotnet run
```

API available at: `http://localhost:5000`
Swagger UI at: `http://localhost:5000` (root URL)

### Run Tests

```bash
cd tests/OrderProcessing.Tests
dotnet test
```

---

## Sample API Usage

### Create an Order

```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": "CUST-001",
    "customerName": "Ethiraj Murugan",
    "items": [
      {
        "productId": "PROD-001",
        "productName": "Laptop",
        "quantity": 1,
        "unitPrice": 999.99
      }
    ]
  }'
```

### Get Order by ID

```bash
curl http://localhost:5000/api/orders/{orderId}
```

### Get All Pending Orders

```bash
curl http://localhost:5000/api/orders?status=PENDING
```

### Update Order Status

```bash
curl -X PUT http://localhost:5000/api/orders/{orderId}/status \
  -H "Content-Type: application/json" \
  -d '{"status": "SHIPPED"}'
```

### Cancel an Order

```bash
curl -X DELETE http://localhost:5000/api/orders/{orderId}
```

---

## Design Decisions

### 1. Repository Pattern
Abstracts data access behind `IOrderRepository` — easy to swap in-memory store with SQL Server/PostgreSQL by implementing the interface.

### 2. SOLID Principles
- **S** — Each class has one responsibility (Service, Repository, Controller, BackgroundService all separate)
- **O** — Status transitions are data-driven — adding new statuses doesn't require modifying existing logic
- **L** — Interfaces are substitutable (InMemoryOrderRepository can be replaced with SqlOrderRepository)
- **I** — Segregated interfaces (IOrderService, IOrderRepository)
- **D** — All dependencies injected via constructor — fully testable with Moq

### 3. Background Service
Uses `PeriodicTimer` (.NET 6+) — more efficient than `Task.Delay` loops. Scoped services resolved per execution to avoid memory leaks.

### 4. Global Exception Middleware
Centralised error handling maps exceptions to HTTP status codes — no try/catch in controllers.

### 5. Status Transition Validation
Dictionary-driven valid transitions — prevents invalid state changes (e.g., DELIVERED → PENDING).

---

## AI Tools Used

### Cursor AI
- Used to scaffold the initial project structure and boilerplate
- **Issue found:** Generated `Task.Delay` loop in background service — replaced with more efficient `PeriodicTimer`
- **Correction:** Rewrote background service using .NET 6+ `PeriodicTimer` pattern

### GitHub Copilot
- Used for test case suggestions and edge case identification
- **Issue found:** Suggested tests didn't cover invalid status transitions
- **Correction:** Added `[Theory]` tests for all valid transitions and invalid transition edge cases

### ChatGPT
- Used to validate SOLID principle application in the architecture
- **Issue found:** Initial design had repository logic in the controller
- **Correction:** Extracted to dedicated service layer following Single Responsibility

---

## Author

**Ethiraj Murugan**
Senior Software Engineer | Assistant Manager — EY
github.com/ethiraj-murugan
