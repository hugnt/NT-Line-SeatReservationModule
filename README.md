# SeatReservation

A cinema seat reservation system built with **.NET 10**, **Hexagonal Architecture (Ports & Adapters)**, **.NET Aspire**, **Redis**, **EF Core**, and a **React + Vite** frontend. It serves as a practical, end-to-end showcase of production API contract design, distributed orchestration & observability, and advanced Dependency Injection patterns.

---

## Why Cinema Seat Reservation?

Cinema ticket booking is an ideal real-world domain because it naturally triggers the hardest backend challenges without artificial demos:
- **High-read, high-contention traffic:** Many guests view the same 72-seat map simultaneously (ideal for **Redis read-through caching**), while competing to hold the exact same seats (requiring **atomic all-or-nothing locking** and `409 Conflict` handling).
- **Stateful checkout lifecycle:** A booking transitions strictly through `Available → Locked (5-min TTL) → Confirmed` or `Released`, making it a natural fit for **HATEOAS (`_links`)** and **Idempotency Keys** to prevent duplicate payment charges.
- **Evolving contracts & multiple providers:** Upgrading from single-seat cash booking (`v1`) to multi-seat + Sweetbox pairs + multiple payment gateways (`v2`: `Momo`, `Vnpay`, `Cash`) directly demonstrates **API Versioning**, **FluentValidation**, **Keyed Services + Factory**, and **Scrutor Decorators**.

---

## App Preview

### React Frontend
| Interactive Seat Map & Checkout | Built-in Dev / Aspire Lab | Confirmed E-Ticket |
| :---: | :---: | :---: |
| ![Seat Map & Checkout](docs/assets/app-seat-map.png) | ![Dev / Aspire Lab Drawer](docs/assets/app-dev-lab.png) | ![Confirmed E-Ticket](docs/assets/app-eticket.png) |

### .NET Aspire Dashboard & Observability
| Aspire Overview & Resources | Distributed Traces (`API` + `Redis`) | Custom Span Detail (`Reservation.HoldSeats`) |
| :---: | :---: | :---: |
| ![Aspire Overview](docs/assets/aspire-overview.png) | ![Aspire Traces](docs/assets/aspire-traces-list.png) | ![Aspire Trace Detail](docs/assets/aspire-trace-detail.png) |

---

## Key Features Built for Each KPI

- **KPI 1 — API Contracts & Testing:**
  - Dual API versions (`v1` deprecated with `Sunset` header vs `v2` active) under Minimal APIs.
  - Dynamic HATEOAS `_links` driving checkout actions (`hold-seats`, `confirm-payment`, `release-seat`, `download-eticket`) directly in the React UI.
  - Per-guest Fixed Window Rate Limiting (`10 req/min` → `429`), Redis-backed `Idempotency-Key` replay (`X-Idempotency-Replay: true`), two-tier validation (DataAnnotations + FluentValidation for Sweetbox pairing), Swagger UI (`/swagger`), and an in-app **Dev / Aspire Lab** plus automated `Aspire.Hosting.Testing` integration tests.
- **KPI 2 — .NET Aspire & Observability:**
  - Single-command orchestration of `redis-cache` (+ RedisInsight), `dotnet-apiservice`, and `react-frontend` via `SeatReservation.AppHost`.
  - Redis caching (`cinema:seats:cache`, `cinema:seat-types:cache`), 5-minute reservation holds (`cinema:hold:{id}`), and idempotency storage (`idempotency:{path}:{key}`).
  - Full OpenTelemetry traces (`Reservation.HoldSeats`, `Reservation.Confirm`, `Reservation.Release`), custom counters (`cinema.seats.conflict`, `cinema.reservations.confirmed`), structured logs, and `/health` + `/alive` probes in the Aspire Dashboard.
- **KPI 3 — Advanced Dependency Injection:**
  - Keyed Services + `PaymentGatewayFactory` resolving `Momo`, `Vnpay`, and `Cash` gateways at runtime.
  - Scrutor Decorators (`CachingSeatDecorator`, `TelemetryReservationDecorator`) keeping caching and telemetry completely outside core business services.
  - Hexagonal DI extension methods (`AddCore`, `AddOutboundAdapters`, `AddInboundAdapters`) with `ValidateScopes = true` and `ValidateOnBuild = true`.

---

## Architecture Overview

```mermaid
flowchart LR
    UI["React + Vite UI<br/>(SeatReservation.UI)"]
    subgraph API["Hexagonal API (SeatReservation.API)"]
        In["Adapters/In<br/>Endpoints, Filters, Rate Limiter"]
        Core["Core<br/>Services, Validators, Ports"]
        Out["Adapters/Out<br/>Decorators, Payment Factory, Redis, EF Core"]
        In --> Core --> Out
    end
    Redis[("Redis Cache<br/>(redis-cache + RedisInsight)")]
    DB[("EF Core Database<br/>(InMemory default)")]
    Aspire["Aspire Dashboard<br/>(Logs, Traces, Metrics, Health)"]

    UI -->|"HTTP /api/v1 & /api/v2"| In
    Out -->|"Seat Cache, Holds, Idempotency"| Redis
    Out -->|"Seats, SeatTypes, Invoices"| DB
    API -.->|"OTLP Telemetry"| Aspire
```

---

## Documentation & KPI Matrix

| KPI | Focus Area | Documentation |
| --- | --- | --- |
| **KPI 1** | API Contracts, Versioning, HATEOAS, Rate Limiting, Idempotency, Validation & Integration Tests | [01 - API Contracts & Testing](docs/01-api-contracts/README.md) |
| **KPI 2** | .NET Aspire Orchestration, Redis Caching/Holds & OpenTelemetry Observability | [02 - Aspire & Observability](docs/02-aspire-observability/README.md) |
| **KPI 3** | Keyed Services + Factory, Scrutor Decorators & DI Lifecycle Validation | [03 - Advanced Dependency Injection](docs/03-advanced-di/README.md) |

---

## Quick Start

### Prerequisites
- **.NET 10 SDK** (`net10.0`)
- **Docker** or another OCI container runtime (required by Aspire to run the `redis-cache` container)
- **Node.js & npm** (used by Aspire's `AddViteApp` to run `SeatReservation.UI`)

### Run the Full Stack via Aspire AppHost
```bash
dotnet run --project SeatReservation.AppHost
```
This starts the Aspire Dashboard, the `redis-cache` container (with RedisInsight), `dotnet-apiservice` (`SeatReservation.API`), and `react-frontend` (`SeatReservation.UI`).

### Run Integration Tests
Make sure your container runtime (Docker) is running, then execute:
```bash
dotnet test SeatReservation.IntegrationTests
```
Tests boot the real `SeatReservation.AppHost` with `DISABLE_FRONTEND=true` via `Aspire.Hosting.Testing` and run against a live Redis container.

---

## Quick Access

| Service | Local URL | Notes |
| --- | --- | --- |
| **Aspire Dashboard** | `https://localhost:17183` / `http://localhost:15040` | Configured in [SeatReservation.AppHost/Properties/launchSettings.json](SeatReservation.AppHost/Properties/launchSettings.json) |
| **React Frontend UI** | `http://localhost:5173` | Proxies `/api` to `dotnet-apiservice` (see [SeatReservation.UI/vite.config.ts](SeatReservation.UI/vite.config.ts)); port may also be assigned by Aspire |
| **OpenAPI / Swagger UI** | `https://localhost:7295/swagger` / `http://localhost:5212/swagger` | Serves `/openapi/v1.json` and `/openapi/v2.json` in `Development` (see [SeatReservation.API/Program.cs](SeatReservation.API/Program.cs)) |
| **Health Checks** | `/health` and `/alive` | Mapped on `dotnet-apiservice` in `Development` via [SeatReservation.ServiceDefaults/Extensions.cs](SeatReservation.ServiceDefaults/Extensions.cs) |
