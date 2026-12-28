[← Back to Home](../../README.md)

# KPI 2: .NET Aspire Orchestration, Redis & Observability

This document explains how `SeatReservation` orchestrates its frontend, backend API, and Redis container with **.NET Aspire**, how **Redis** and **EF Core** collaborate on caching, holds, and locking, and how **OpenTelemetry** feeds the Aspire Dashboard.

---

## Live Observations on Aspire Dashboard

This section captures real screenshots from the Aspire Dashboard (`https://localhost:17183`) and explains what each telemetry view proves about the running system.

### 1. Resources Overview (Orchestration & Health)
![Aspire Dashboard — Resources Overview](../assets/aspire-overview.png)
- **What is observed:** All orchestrated resources—`redis-cache` (Docker container), `dotnet-apiservice` (`SeatReservation.API`), and `react-frontend` (`SeatReservation.UI` via Vite)—show status **Running** with healthy probes (`/health` and `/alive`).
- **Why it matters:** Confirms `AppHost.cs` dependency ordering (`WaitFor(cache)` → `WaitFor(api)`) and service discovery wiring worked without manual `.env` or connection-string setup.

### 2. Distributed Traces (End-to-End Request & Custom Spans)
| Distributed Traces List (`API` + `Redis`) | Custom Span Detail (`Reservation.HoldSeats`) |
| :---: | :---: |
| ![Aspire Traces List](../assets/aspire-traces-list.png) | ![Aspire Trace Detail](../assets/aspire-trace-detail.png) |

- **What is observed:** Clicking a `POST /api/v2/reservations` or `POST /api/v2/reservations/{id}/confirm` trace shows the full timeline from ASP.NET Core HTTP handling down to custom domain spans (`Reservation.HoldSeats`, `Reservation.Confirm`, `Reservation.Release`) and Redis calls.
- **Key span tags to verify:** `guest_id`, `seats.count`, `reservation.id`, `payment.provider`, and `invoice.number`, plus `Ok` vs `Error` span status when a `409 Conflict` occurs.

### 3. Metrics & Custom Business Counters
| `cinema.seats.conflict` | `cinema.reservations.confirmed` |
| :---: | :---: |
| ![Metric — cinema.seats.conflict](../assets/kpi2-metrics-conflict.png) | ![Metric — cinema.reservations.confirmed](../assets/kpi2-metrics-confirmed.png) |

- **What is observed:** Under `dotnet-apiservice` → **Metrics** → `SeatReservation.Telemetry`, the live charts track custom counters:
  - `cinema.seats.conflict`: spikes immediately when two guests race for the same seat (`409 Conflict`).
  - `cinema.reservations.confirmed`: increments on every successful payment confirmation.
- **Why it matters:** Combines standard ASP.NET Core / Runtime metrics with real business KPIs in one dashboard.

### 4. Structured Logs (Correlated by TraceId)
![Aspire Dashboard — Structured Logs Correlated by TraceId](../assets/kpi2-aspire-logs.png)
- **What is observed:** Structured log entries from `dotnet-apiservice` include formatted messages, scopes, and clickable `TraceId` links that jump directly to the matching distributed trace.
- **Why it matters:** Eliminates manual log grepping when diagnosing `400`, `409`, or `429` responses.

### 5. RedisInsight (Live Cache, Holds & Idempotency Keys)
![RedisInsight — Live Keys & TTLs](../assets/kpi2-redis-insight.png)
- **What is observed:** Opening RedisInsight from `redis-cache` displays active keys with live TTL countdowns: `cinema:seats:cache` (10s), `cinema:seat-types:cache` (10m), `cinema:hold:{id}` (5m), and `idempotency:{path}:{key}` (5m).
- **Why it matters:** Visually verifies cache-aside population, immediate seat-cache invalidation on hold/release, and idempotent replay storage.

---

## 1. AppHost & ServiceDefaults Orchestration (Frontend + API + Redis)

### 1.1. Implementation & Execution Flow
Distributed orchestration is defined in [`SeatReservation.AppHost/AppHost.cs`](../../SeatReservation.AppHost/AppHost.cs), while shared observability, health checks, resilience, and service discovery are centralized in [`SeatReservation.ServiceDefaults/Extensions.cs`](../../SeatReservation.ServiceDefaults/Extensions.cs).

**Runtime flow:**
1. **Redis Resource:** `AppHost.cs` provisions a persistent Redis container (`AddRedis("redis-cache").WithLifetime(ContainerLifetime.Persistent).WithRedisInsight()`), which also starts RedisInsight for inspecting keys.
2. **Backend API Resource:** `AddDotnetProject("dotnet-apiservice", "../SeatReservation.API/SeatReservation.API.csproj")` receives the Redis connection string under connection name `"cache"` via `.WithReference(cache, connectionName: "cache")` and delays startup with `.WaitFor(cache)`.
3. **Frontend Resource:** Unless `DISABLE_FRONTEND=true` (used by integration tests), `AddViteApp("react-frontend", "../SeatReservation.UI")` runs npm/Vite with `.WithExternalHttpEndpoints()`, `.WithReference(api)`, and `.WaitFor(api)`. [`SeatReservation.UI/vite.config.ts`](../../SeatReservation.UI/vite.config.ts) reads Aspire's injected `services__apiservice__http__0` environment variable to proxy `/api` requests to the API.
4. **Service Defaults:** [`Program.cs`](../../SeatReservation.API/Program.cs) calls `builder.AddServiceDefaults()` and `builder.AddRedisClient("cache")` (from `Aspire.StackExchange.Redis`), then `app.MapDefaultEndpoints()` to wire OpenTelemetry, HTTP resilience, service discovery, and health endpoints.

**Orchestration snippet (`SeatReservation.AppHost/AppHost.cs`):**
```csharp
var cache = builder.AddRedis("redis-cache")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithRedisInsight();

var api = builder.AddDotnetProject("dotnet-apiservice", "../SeatReservation.API/SeatReservation.API.csproj")
    .WithReference(cache, connectionName: "cache")
    .WaitFor(cache);

if (!disableFrontend)
{
    builder.AddViteApp("react-frontend", "../SeatReservation.UI")
        .WithNpm()
        .WithExternalHttpEndpoints()
        .WithReference(api)
        .WaitFor(api);
}
```

### 1.2. Theory Reference
> 📖 Read [.NET Aspire Theory](./theory/dotnet-aspire.md) — Understand Aspire's AppHost, ServiceDefaults, service discovery, and local container orchestration.

---

## 2. Redis Roles (Caching, Reservation Holds, Idempotency & Concurrency)

### 2.1. Implementation & Execution Flow
`SeatReservation.API` connects to Redis via `builder.AddRedisClient("cache")` in [`Program.cs`](../../SeatReservation.API/Program.cs), which registers `IConnectionMultiplexer`. Cache keys are defined in [`RedisKeys.cs`](../../SeatReservation.API/Adapters/Out/Redis/RedisKeys.cs) and accessed through shared base classes in [`RedisCacheBase.cs`](../../SeatReservation.API/Adapters/Out/Redis/RedisCacheBase.cs).

| Role | Redis Key / Storage | TTL | Implementing Files |
| --- | --- | --- | --- |
| **Seat Map Cache** | `cinema:seats:cache` | 10 seconds | [`RedisSeatCache.cs`](../../SeatReservation.API/Adapters/Out/Redis/RedisSeatCache.cs), [`CachingSeatDecorator.cs`](../../SeatReservation.API/Adapters/Out/Decorators/CachingSeatDecorator.cs) |
| **Seat Types Cache** | `cinema:seat-types:cache` | 10 minutes | [`RedisSeatTypeCache.cs`](../../SeatReservation.API/Adapters/Out/Redis/RedisSeatTypeCache.cs), [`CachingSeatDecorator.cs`](../../SeatReservation.API/Adapters/Out/Decorators/CachingSeatDecorator.cs) |
| **Temporary Reservation Holds** | `cinema:hold:{reservationId:N}` | 5 minutes | [`RedisReservationHoldCache.cs`](../../SeatReservation.API/Adapters/Out/Redis/RedisReservationHoldCache.cs), [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs) |
| **Idempotency Response Cache** | `idempotency:{requestPath}:{key}` | 5 minutes | [`IdempotencyFilter.cs`](../../SeatReservation.API/Adapters/In/Filters/IdempotencyFilter.cs) |
| **Atomic Seat Locks & Confirmed Invoices** | EF Core (`Seats`, `SeatTypes`, `Invoices`) | Persisted (`LockedUntil` 5m for holds) | [`SeatRepository.cs`](../../SeatReservation.API/Adapters/Out/Persistence/Repositories/SeatRepository.cs), [`InvoiceRepository.cs`](../../SeatReservation.API/Adapters/Out/Persistence/Repositories/InvoiceRepository.cs) |

**Runtime flow:**
1. **Read-Through Caching:** `GET /api/v{1|2}/seats` hits `CachingSeatDecorator`, which checks `cinema:seats:cache`. On a miss, it loads the 72 seats from [`SeatRepository.cs`](../../SeatReservation.API/Adapters/Out/Persistence/Repositories/SeatRepository.cs) (auto-releasing any expired `LockedUntil` seats) and caches the result for 10 seconds.
2. **Atomic All-or-Nothing Lock & Hold Creation:** `ReservationService.HoldSeatsAsync` calls `SeatRepository.TryLockSeatsAsync`, which uses `SemaphoreSlim LockGate` (plus a database transaction for relational providers) to verify every requested seat is available before locking all of them atomically. It then writes the `ReservationHold` to Redis (`cinema:hold:{id}`) for 5 minutes and immediately invalidates `cinema:seats:cache`.
3. **Confirm & Release:** `ConfirmAsync` reads the active hold from Redis, charges the selected payment gateway, marks seats `Confirmed` in `SeatRepository`, persists the `Invoice` in [`InvoiceRepository.cs`](../../SeatReservation.API/Adapters/Out/Persistence/Repositories/InvoiceRepository.cs), removes the Redis hold key, and invalidates `cinema:seats:cache`. `ReleaseAsync` unlocks seats, removes the Redis hold key, and invalidates `cinema:seats:cache`.
4. **Idempotent Replay:** `IdempotencyFilter` stores successful `2xx` responses in Redis under `idempotency:{path}:{key}` so duplicate hold/confirm retries return the exact original payload.

### 2.2. Theory Reference
> 📖 Read [Redis Concurrency & Caching Theory](./theory/redis-concurrency-caching.md) — Explore cache-aside, TTL invalidation, distributed locks, and race-condition prevention.

---

## 3. Aspire Dashboard Observability (Resources, Traces, Metrics, Logs & Health Checks)

### 3.1. Implementation & Execution Flow
OpenTelemetry and health checks are configured in [`SeatReservation.ServiceDefaults/Extensions.cs`](../../SeatReservation.ServiceDefaults/Extensions.cs), while custom domain spans and counters are defined in [`TelemetryConstants.cs`](../../SeatReservation.API/Adapters/Out/Decorators/TelemetryConstants.cs) and emitted by [`TelemetryReservationDecorator.cs`](../../SeatReservation.API/Adapters/Out/Decorators/TelemetryReservationDecorator.cs).

**Runtime flow:**
1. **Telemetry Pipeline (`ConfigureOpenTelemetry`):**
   - **Logs:** `builder.Logging.AddOpenTelemetry(...)` captures formatted messages and scopes.
   - **Metrics:** Registers ASP.NET Core, HttpClient, and .NET Runtime instrumentation plus custom meter `"SeatReservation.Telemetry"`.
   - **Tracing:** Registers ASP.NET Core (excluding `/health` and `/alive`), HttpClient, the app's `ActivitySource`, and custom source `"SeatReservation.Telemetry"`.
   - **OTLP Exporter:** Enabled automatically when Aspire injects `OTEL_EXPORTER_OTLP_ENDPOINT`.
2. **Custom Activities & Counters (`TelemetryReservationDecorator`):**
   - **Spans:** `Reservation.HoldSeats` (tags: `guest_id`, `seats.count`), `Reservation.Confirm` (tags: `reservation.id`, `payment.provider`, `invoice.number`), and `Reservation.Release` (tag: `reservation.id`).
   - **Counters:** `cinema.seats.conflict` (incremented on `ErrorType.Conflict`) and `cinema.reservations.confirmed` (incremented on successful payment confirmation).
3. **Health Checks (`AddDefaultHealthChecks` & `MapDefaultEndpoints`):**
   - Registers a `"self"` check tagged `"live"`.
   - In `Development`, maps `/health` (readiness: all checks, including the Redis check added by `Aspire.StackExchange.Redis`) and `/alive` (liveness: only checks tagged `"live"`).

**Telemetry constants (`TelemetryConstants.cs`):**
```csharp
public const string SourceName = "SeatReservation.Telemetry";
// Activities: "Reservation.HoldSeats", "Reservation.Confirm", "Reservation.Release"
// Metrics:    "cinema.seats.conflict", "cinema.reservations.confirmed"
```

### 3.2. Theory Reference
> 📖 Read [OpenTelemetry & Observability Theory](./theory/opentelemetry-observability.md) — Learn the three pillars of observability (logs, metrics, traces), OTLP, and readiness vs liveness probes.

---

## Quick Verification / Demo

1. **Resources & Endpoints:** Run `dotnet run --project SeatReservation.AppHost`, open the Aspire Dashboard (`https://localhost:17183`), and verify `redis-cache`, `dotnet-apiservice`, and `react-frontend` are all **Running** and **Healthy**.
2. **Distributed Traces:** Hold a seat and confirm payment in the React UI, then open the **Traces** tab in the Aspire Dashboard to inspect the `Reservation.HoldSeats` and `Reservation.Confirm` spans with their custom tags (`guest_id`, `payment.provider`, `invoice.number`).
3. **Custom Metrics:** Trigger **Test 409 Conflict** and a successful booking in the UI, then open the **Metrics** tab for `dotnet-apiservice` under `SeatReservation.Telemetry` to view `cinema.seats.conflict` and `cinema.reservations.confirmed`.
4. **Redis Keys & Health Probes:** Open **RedisInsight** from the Aspire Dashboard to inspect `cinema:seats:cache`, `cinema:hold:*`, and `idempotency:*` keys, and verify `GET /health` and `GET /alive` on `dotnet-apiservice` both return `Healthy`.
