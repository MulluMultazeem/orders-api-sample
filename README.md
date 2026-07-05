# Orders API Sample

A small ASP.NET Core REST API demonstrating a clean, layered architecture for
order management — built to show separation of concerns, testability, and
patterns used in production backend systems.

## Architecture

The project follows a strict layering pattern:

Controller  →  Service  →  Repository  →  Database (EF Core)

- **`OrdersController.cs`** — Thin HTTP layer. Handles routing, status codes,
  and request/response shaping only. No business logic lives here.
- **`OrderService.cs`** — Owns all business rules (e.g. stock validation
  before order creation). Depends only on interfaces, not concrete
  implementations, which is what makes it fully unit-testable.
- **`OrderRepository.cs`** — EF Core data access layer. Isolated behind
  `IOrderRepository` so the service layer never needs to know it's talking
  to SQL Server.
- **`OrderModels.cs`** — Domain model plus request/response DTOs. DTOs are
  kept separate from the domain entity so the API contract can evolve
  independently of the database schema.
- **`OrderServiceTests.cs`** — xUnit + Moq tests covering the service layer.
  Because the service depends only on interfaces, every test runs without a
  database or network call.

## Why this structure

Keeping the controller and repository "dumb" means almost all business logic
sits in one place (`OrderService`), which makes it:

- Easy to unit test without spinning up a database
- Easy to reason about — one class to check for order-creation rules
- Easy to extend — a new caller (background job, gRPC endpoint) gets the
  same guarantees for free

## Endpoints

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/v2/orders/{id}` | Retrieve an order by id |
| `POST` | `/api/v2/orders` | Create a new order |
| `PATCH` | `/api/v2/orders/{id}/status` | Update an order's sync status |

## Tech stack

- ASP.NET Core / .NET 6
- Entity Framework Core
- xUnit + Moq for testing

## Notes

This is a sample/portfolio project extracted from patterns used in
production backend work — not a full runnable solution (no `Startup.cs`,
`DbContext`, or `IStockChecker` implementation included). It's meant to
illustrate architecture and testing approach rather than serve as a
deployable app.
