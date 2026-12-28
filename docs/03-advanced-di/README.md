[← Back to Home](../../README.md)

# KPI 3: Advanced Dependency Injection & Architecture

This document explains how `SeatReservation.API` uses **.NET Keyed Services + Factory**, **Scrutor Decorators**, and **Hexagonal DI modularization with strict build/scope validation** to keep business logic clean and testable.

---

## 1. Keyed Services + Factory Pattern (Payment Gateways)

### 1.1. Implementation & Execution Flow
Payment providers are defined in the [`PaymentProvider`](../../SeatReservation.API/Core/Models/Enums/PaymentProvider.cs) enum (`Momo`, `Vnpay`, `Cash`), exposed through the core outbound ports [`IPaymentGateway.cs`](../../SeatReservation.API/Core/Ports/Out/IPaymentGateway.cs) and [`IPaymentGatewayFactory.cs`](../../SeatReservation.API/Core/Ports/Out/IPaymentGatewayFactory.cs), and registered in [`Adapters/Out/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/Out/ServiceRegistration.cs).

**Runtime flow:**
1. Each gateway implementation is registered as a scoped keyed service using its `PaymentProvider` enum value as the DI key:
   - `PaymentProvider.Momo` → [`MomoPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/MomoPaymentGateway.cs) (`INV-MOMO-...`)
   - `PaymentProvider.Vnpay` → [`VnpayPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/VnpayPaymentGateway.cs) (`INV-VNP-...`)
   - `PaymentProvider.Cash` → [`CashPaymentGateway.cs`](../../SeatReservation.API/Adapters/Out/Payments/CashPaymentGateway.cs) (`INV-CASH-...`)
2. [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs) depends only on `IPaymentGatewayFactory` (never directly on `IServiceProvider` or concrete gateway classes).
3. During `ConfirmAsync`, `ReservationService` calls `paymentGatewayFactory.GetGateway(paymentProvider)`.
4. [`PaymentGatewayFactory.cs`](../../SeatReservation.API/Adapters/Out/Payments/PaymentGatewayFactory.cs) resolves the matching implementation via `sp.GetKeyedService<IPaymentGateway>(provider)` and returns `Result.Success(gateway)` or `DomainErrors.Payment.Unsupported(provider)`.

**Registration & resolution snippet:**
```csharp
// Adapters/Out/ServiceRegistration.cs
services.AddKeyedScoped<IPaymentGateway, MomoPaymentGateway>(PaymentProvider.Momo);
services.AddKeyedScoped<IPaymentGateway, VnpayPaymentGateway>(PaymentProvider.Vnpay);
services.AddKeyedScoped<IPaymentGateway, CashPaymentGateway>(PaymentProvider.Cash);
services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();

// Adapters/Out/Payments/PaymentGatewayFactory.cs
var gateway = sp.GetKeyedService<IPaymentGateway>(provider);
```

### 1.2. Theory Reference
> 📖 Read [Keyed Services & Factory Pattern Theory](./theory/keyed-services-and-factory.md) — Learn how .NET 8+ keyed DI eliminates switch statements and service-locator leaks in domain code.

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

## 3. DI Registration Review & Optimization (Hexagonal Modules, Lifetimes & Validation)

### 3.1. Implementation & Execution Flow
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

### 3.2. Theory Reference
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
