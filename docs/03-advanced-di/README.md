[← Back to Home](../../README.md)

# KPI 3: Advanced Dependency Injection & Architecture

This document explains how `SeatReservation.API` uses **.NET Keyed Services + Factory**, **Scrutor Decorators**, and **Hexagonal DI modularization with strict build/scope validation** to keep business logic clean and testable.

---

## 1. Keyed Services (Payment Gateways)

### 1.1. Implementation & Execution Flow
Payment providers are defined in the [`PaymentProvider`](../../SeatReservation.API/Core/Models/Enums/PaymentProvider.cs) enum (`Momo`, `Vnpay`, `Cash`), exposed through the outbound port [`IPaymentGateway.cs`](../../SeatReservation.API/Core/Ports/Out/IPaymentGateway.cs), and registered as keyed services in [`Adapters/Out/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/ServiceRegistration.cs).

**Runtime flow:**
1. Each payment gateway implementation is registered as a scoped keyed service using its `PaymentProvider` enum value as the DI key:
   - `PaymentProvider.Momo` → [`MomoPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/MomoPaymentGateway.cs) (`INV-MOMO-...`)
   - `PaymentProvider.Vnpay` → [`VnpayPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/VnpayPaymentGateway.cs) (`INV-VNP-...`)
   - `PaymentProvider.Cash` → [`CashPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/CashPaymentGateway.cs) (`INV-CASH-...`)
2. Instead of injecting all three gateways into a service constructor and branching with `if/else` or `switch`, only the single gateway matching the requested key is instantiated per request.
3. Adding a new payment gateway only requires implementing `IPaymentGateway` and adding one `AddKeyedScoped` registration line—no existing business service needs to change.

**Registration snippet (`Adapters/Out/ServiceRegistration.cs`):**
```csharp
services.AddKeyedScoped<IPaymentGateway, MomoPaymentGateway>(PaymentProvider.Momo);
services.AddKeyedScoped<IPaymentGateway, VnpayPaymentGateway>(PaymentProvider.Vnpay);
services.AddKeyedScoped<IPaymentGateway, CashPaymentGateway>(PaymentProvider.Cash);
```

### 1.2. Theory Reference
> 📖 Read [Keyed Services & Factory Pattern Theory](./theory/keyed-services-and-factory.md) — Learn how .NET 8+ keyed DI registers multiple implementations under one interface and eliminates `switch` statements.

---

## 2. Decorator Pattern (Scrutor — Caching & Telemetry)

### 2.1. Implementation & Execution Flow
Cross-cutting concerns (Redis read-through caching and OpenTelemetry instrumentation) are kept completely out of `Core/Services` by wrapping the core inbound ports with **Scrutor** (`services.Decorate<TInterface, TDecorator>()`) in [`Adapters/Out/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/ServiceRegistration.cs).

**Runtime flow:**
1. [`Core/ServiceRegistration.cs`](../../SeatReservation.API/Core/ServiceRegistration.cs) registers the pure business implementations first:
   - `ISeatService` → [`SeatService.cs`](../../SeatReservation.API/Core/Services/SeatService.cs)
   - `IReservationService` → [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs)
2. [`Adapters/Out/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/ServiceRegistration.cs) runs next in [`Program.cs`](../../SeatReservation.API/Program.cs) and applies two Scrutor decorators:
   - `services.Decorate<ISeatService, CachingSeatDecorator>()` → [`CachingSeatDecorator.cs`](../../SeatReservation.API/Adapters/Out/Decorators/CachingSeatDecorator.cs) intercepts `GetSeatsAsync` (10s TTL) and `GetSeatTypesAsync` (10m TTL), returning cached Redis data on a hit or delegating to `SeatService` on a miss.
   - `services.Decorate<IReservationService, TelemetryReservationDecorator>()` → [`TelemetryReservationDecorator.cs`](../../SeatReservation.API/Adapters/Out/Decorators/TelemetryReservationDecorator.cs) wraps `HoldSeatsAsync`, `ConfirmAsync`, and `ReleaseAsync` with OpenTelemetry `ActivitySource` spans and `Meter` counters (`cinema.seats.conflict`, `cinema.reservations.confirmed`).
3. Endpoints inject `ISeatService` or `IReservationService` and transparently receive the decorated pipeline without knowing caching or telemetry exists.

**Registration order in `Program.cs`:**
```csharp
builder.Services
    .AddCore()                               // 1. Registers SeatService & ReservationService
    .AddOutboundAdapters(builder.Configuration) // 2. Decorates them with Scrutor
    .AddInboundAdapters();                   // 3. Registers endpoints, versioning, rate limiter
```

### 2.2. Theory Reference
> 📖 Read [Decorator Pattern Theory](./theory/decorator-pattern.md) — Understand how decorators separate cross-cutting concerns from business logic while preserving the Open/Closed Principle.

---

## 3. DI Factory Pattern (`IPaymentGatewayFactory`)

### 3.1. Implementation & Execution Flow
While Keyed Services handle registering multiple `IPaymentGateway` implementations, injecting `IServiceProvider` directly into [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs) would leak the **Service Locator anti-pattern** into the domain layer. Instead, `SeatReservation.API` isolates runtime resolution behind the core port [`IPaymentGatewayFactory.cs`](../../SeatReservation.API/Core/Ports/Out/IPaymentGatewayFactory.cs) and its adapter implementation [`PaymentGatewayFactory.cs`](../../SeatReservation.API/Adapters/Out/Payments/PaymentGatewayFactory.cs).

**Runtime flow:**
1. [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs) injects only `IPaymentGatewayFactory`—it has zero dependency on `IServiceProvider` or concrete gateway classes.
2. During `ConfirmAsync`, `ReservationService` calls `paymentGatewayFactory.GetGateway(paymentProvider)` with the provider chosen by the guest at runtime.
3. [`PaymentGatewayFactory.cs`](../../SeatReservation.API/Adapters/Out/Payments/PaymentGatewayFactory.cs) resolves the matching scoped keyed service via `sp.GetKeyedService<IPaymentGateway>(provider)`.
4. If the provider is registered, it returns `Result.Success(gateway)`; otherwise, it returns a typed domain error (`DomainErrors.Payment.Unsupported(provider)`) instead of throwing a raw DI exception.

**Factory registration & resolution snippet:**
```csharp
// Adapters/Out/ServiceRegistration.cs
services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();

// Adapters/Out/Payments/PaymentGatewayFactory.cs
public Result<IPaymentGateway> GetGateway(PaymentProvider provider)
{
    var gateway = sp.GetKeyedService<IPaymentGateway>(provider);
    return gateway is not null
        ? Result.Success(gateway)
        : Result.Failure<IPaymentGateway>(DomainErrors.Payment.Unsupported(provider));
}
```

### 3.2. Theory Reference
> 📖 Read [DI Factory Pattern Theory](./theory/di-factory-pattern.md) — Deep dive into Interface Factories, `ActivatorUtilities.CreateInstance` for runtime constructor parameters, and why Interface Factories beat `Func<>` delegates and Service Locators.

---

## 4. Review & Optimize Service Registrations (Correctness & Performance)

### 4.1. Common DI Pitfalls & Optimization Matrix
The table below summarizes the 6 most common DI registration mistakes in real-world .NET projects—and how applying Keyed Services, Decorators, Factories, and strict container settings fixes them for both **correctness** and **performance**:

| Real-World Case (Basic / Tangled Setup) | Problematic Code (Before) | Risk (Correctness / Performance) | Fix (Pattern / Config) & Impact |
| :--- | :--- | :--- | :--- |
| **1. Captive Dependency (Mismatched Lifetimes)**<br>Injecting a `Scoped` service (like `DbContext`) into a `Singleton` (like `BackgroundService` or a Cache). | `class CleanupJob(AppDbContext db) : BackgroundService` | **Correctness:** Multi-threading crashes, `ObjectDisposedException`, and stale data held across requests. | **DI Config:** Enable `ValidateScopes = true` & `ValidateOnBuild = true`; use `IServiceScopeFactory.CreateScope()` inside Singletons.<br>➔ **Impact:** Catches lifetime mismatches immediately at startup instead of crashing in production. |
| **2. Heavy Transient (Repeatedly Creating Heavy Objects)**<br>Registering Redis or external SDKs as `Transient`, or calling `new HttpClient()` inside services. | `services.AddTransient<IConnectionMultiplexer>(...)`<br>or `new HttpClient()` | **Performance:** High RAM usage, frequent GC pauses, and **Socket Exhaustion** under load. | **DI Config:** Switch thread-safe clients/multiplexers to `AddSingleton`, and use `AddHttpClient` (`IHttpClientFactory`).<br>➔ **Impact:** Reuses connection pools and significantly reduces `gc.heap.size` and `gc.collections`. |
| **3. Injecting All Implementations + `if/else`**<br>Injecting every payment gateway into a constructor just to pick one at runtime. | `class OrderSvc(Momo m, Vnpay v, Cash c)`<br>`if (type == "momo") m.Pay();` | **Performance & Correctness:** Instantiates VNPay and Cash even when a request only uses MoMo; adding a new gateway forces edits across multiple classes. | **Keyed Services:** `AddKeyedScoped<IPayment, Momo>("momo")`.<br>➔ **Impact:** Instantiates only the single service needed (lower RAM/CPU) and eliminates scattered `if/else` blocks. |
| **4. Mixing Cache / Logs / Metrics into Core Services**<br>Writing Redis caching and telemetry timing logic directly inside business methods. | `GetSeats() { checkCache(); queryDb(); logTime(); }` | **Correctness:** Bloated services, hard to unit-test business logic, easy to forget cache invalidation or accidentally break domain rules. | **Decorator Pattern (Scrutor):** `services.Decorate<ISeatService, CachingDecorator>()`.<br>➔ **Impact:** Cleanly separates infrastructure from business logic (SRP) and makes caching/telemetry easy to toggle. |
| **5. Manual `new` or `Init()` for Runtime Parameters**<br>Passing a runtime value (e.g., `SecretKey` from DB) manually because standard constructor DI cannot supply it. | `new Momo(logger, http, key)`<br>or `momo.Init(key); momo.Pay();` | **Correctness:** Caller must inject child dependencies on its behalf; forgetting `Init()` throws `NullReferenceException`; hard to mock in tests. | **Factory Pattern + DI:** Create `IPaymentFactory` using `ActivatorUtilities.CreateInstance` (or wrapping `GetKeyedService`).<br>➔ **Impact:** Centralizes construction, guarantees valid instances, and keeps unit tests clean. |
| **6. Sprawl in `Program.cs` & Overusing `Func<>` / `IServiceProvider`**<br>Dumping all registrations into `Program.cs` or resolving services via `sp.GetRequiredService` inside lambdas. | `services.AddScoped<Func<string, IPay>>(sp => ...)` | **Correctness:** `ValidateOnBuild` becomes "blind" to missing dependencies hidden inside lambdas; duplicate registrations can silently overwrite each other. | **Modular DI + Interface Factory:** Split registrations (`AddCore`, `AddOutboundAdapters`, `AddInboundAdapters`) and use explicit Interface Factories.<br>➔ **Impact:** Easy to review lifetimes, and the container validates the full DI graph at startup. |

#### 3-Step Quick Verification Checklist When Reviewing DI
1. **Enable `ValidateScopes` & `ValidateOnBuild`** in `Program.cs` to catch captive dependencies and missing registrations immediately on startup.
2. **Audit `AddTransient` and `AddSingleton` registrations:** move thread-safe heavy clients to `Singleton` and keep `DbContext` / request-bound services `Scoped`.
3. **Replace scattered `if/else`, manual `new`, and mixed cache/logging code** with the matching pattern (**Keyed Services**, **Factory**, **Decorator**), then verify `gc.heap.size` and `Traces` in the Aspire Dashboard.

### 4.2. How `SeatReservation.API` Applies These Optimizations
Dependency registration is split cleanly by Hexagonal Architecture boundary, and strict container validation is enforced at startup in [`Program.cs`](../../SeatReservation.API/Program.cs).

**Modular extension methods:**
- **`AddCore()`** ([`Core/ServiceRegistration.cs`](../../SeatReservation.API/Core/ServiceRegistration.cs)): FluentValidation validators + core domain services.
- **`AddOutboundAdapters(configuration)`** ([`Adapters/Out/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/ServiceRegistration.cs)): OpenTelemetry `ActivitySource`/`Meter`, EF Core persistence via `AddPersistence` ([`PersistenceServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/Persistence/PersistenceServiceRegistration.cs)), Redis caches, keyed payment gateways + factory, and Scrutor decorators.
- **`AddInboundAdapters()`** ([`Adapters/In/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/In/ServiceRegistration.cs)): ProblemDetails, `GlobalExceptionHandler`, JSON enum serialization, API versioning, OpenAPI documents, and rate limiting.

**Startup validation (`Program.cs`):**
```csharp
builder.Host.UseDefaultServiceProvider(opt =>
{
    opt.ValidateScopes = true;
    opt.ValidateOnBuild = true;
});
```
- `ValidateScopes = true` prevents **Captive Dependencies** (e.g., a Singleton accidentally injecting a Scoped `SeatReservationDbContext` or `ISeatRepository`) across all environments, not just `Development`.
- `ValidateOnBuild = true` verifies the entire DI graph at `builder.Build()`, failing fast on missing registrations before the server accepts traffic.

**Service lifetime summary:**

| Service / Component | Lifetime | Why |
| --- | --- | --- |
| `IConnectionMultiplexer` (Redis), `ActivitySource`, `Meter` | **Singleton** | Thread-safe, expensive/stateful shared resources reused across all requests |
| `SeatReservationDbContext`, Repositories (`ISeatRepository`, `ISeatTypeRepository`, `IInvoiceRepository`) | **Scoped** | One unit of work per HTTP request; `DbContext` is not thread-safe |
| `ISeatService` + `CachingSeatDecorator`, `IReservationService` + `TelemetryReservationDecorator` | **Scoped** | Depend on scoped repositories and caches; safe from captive dependency |
| `ISeatCache`, `ISeatTypeCache`, `IReservationHoldCache` | **Scoped** | Lightweight wrappers around singleton `IConnectionMultiplexer` |
| Keyed `IPaymentGateway` (`Momo`, `Vnpay`, `Cash`) & `IPaymentGatewayFactory` | **Scoped** | Factory uses the request's scoped `IServiceProvider` to resolve scoped gateways |
| `IValidator<HoldSeatsCommand>` (`HoldSeatsValidator`) | **Scoped** | Registered by `AddValidatorsFromAssemblyContaining<HoldSeatsValidator>()` |

### 4.3. Theory Reference
> 📖 Read [Dependency Injection Fundamentals & Special Cases](./theory/dependency-injection-fundamentals.md) — Deep dive into DIP, IoC, DI types, Singleton/Scoped/Transient examples, nested-lifetime workarounds (`IServiceScopeFactory`, `Func<T>`), and the 3-phase DI Container lifecycle.
>
> 📖 Read [DI Lifetimes & Validation Summary](./theory/di-lifetimes-and-validation.md) — Quick reference table on lifetimes, captive dependencies, and build-time container validation.

---

## Quick Verification / Demo

1. **Keyed Payment Gateways:** Hold seats in the React UI (`v2`), confirm with **Ví MoMo**, then repeat with **VNPay** and **Tiền mặt tại quầy**. Verify the generated invoice prefixes (`INV-MOMO-*`, `INV-VNP-*`, `INV-CASH-*`) in the UI or Swagger UI.
   <!-- TODO: Add screenshot ../assets/kpi3-payment-gateways.png -->
2. **Caching Decorator Latency:** Open **Dev / Aspire Lab** in the React UI and click **Đo thời gian phản hồi Cache** to compare the first `GET /api/v2/seats` call (cache miss) against the second call (served from Redis via `CachingSeatDecorator`).
   <!-- TODO: Add screenshot ../assets/kpi3-cache-decorator.png -->
3. **Telemetry Decorator & Build Validation:** Inspect `Reservation.HoldSeats` and `Reservation.Confirm` spans in the Aspire Dashboard to confirm `TelemetryReservationDecorator` ran around `ReservationService`. You can also verify `ValidateOnBuild` by temporarily commenting out a repository registration in `PersistenceServiceRegistration.cs` and observing the immediate startup exception on `dotnet run`.
   <!-- TODO: Add screenshot ../assets/kpi3-telemetry-decorator.png -->
