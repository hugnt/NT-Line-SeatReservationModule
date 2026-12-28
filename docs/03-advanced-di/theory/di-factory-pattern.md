[Home](../../../README.md) / [KPI 3](../README.md) / **DI Factory Pattern**

# DI Factory Pattern

## 1. Concept & Problem Solved
Standard constructor injection works best when every dependency is known at compile time and can be resolved once when a class is created. In real-world applications, however, you frequently hit three limitations:
1. **Runtime selection:** You do not know which implementation is needed until a request arrives (e.g., the user picks `Momo`, `Vnpay`, or `Cash` at checkout).
2. **Runtime constructor parameters:** A class needs both DI-managed services (`ILogger`, `HttpClient`) **and** values only known at runtime (e.g., a tenant connection string or a per-cinema API key loaded from the database).
3. **Avoiding the Service Locator anti-pattern:** Injecting `IServiceProvider` directly into business services hides their real dependencies, couples domain code to the DI framework, and makes unit testing painful.

The **DI Factory Pattern** solves this by introducing an explicit factory interface (e.g., `IPaymentGatewayFactory` or `ITicketPrinterFactory`) that business services depend on. The factory implementation lives in the adapter/infrastructure layer and handles resolving or constructing the right object at runtime.

---

## 2. Common Implementation Approaches in .NET

### Approach A: Interface Factory Wrapping Keyed Services (Used in `SeatReservation`)
When implementations are fixed at startup but chosen at runtime, combine `AddKeyedScoped` with a thin factory interface.

```csharp
// Core port (no dependency on Microsoft.Extensions.DependencyInjection)
public interface IPaymentGatewayFactory
{
    Result<IPaymentGateway> GetGateway(PaymentProvider provider);
}

// Outbound adapter implementation
public sealed class PaymentGatewayFactory(IServiceProvider sp) : IPaymentGatewayFactory
{
    public Result<IPaymentGateway> GetGateway(PaymentProvider provider)
    {
        var gateway = sp.GetKeyedService<IPaymentGateway>(provider);
        return gateway is not null
            ? Result.Success(gateway)
            : Result.Failure<IPaymentGateway>(DomainErrors.Payment.Unsupported(provider));
    }
}
```
- **Why it works well:** `ReservationService` only depends on `IPaymentGatewayFactory` (easy to mock in unit tests), only the single chosen gateway is instantiated per request, and unsupported providers return a typed domain error instead of throwing raw DI exceptions.

### Approach B: Runtime Parameters with `ActivatorUtilities.CreateInstance`
When an object needs both DI services and runtime values in its constructor, use .NET's built-in `ActivatorUtilities.CreateInstance<T>(sp, runtimeArgs...)` inside a factory—avoiding manual `new(...)` or fragile `Init()` methods.

```csharp
public sealed class TicketPrinter(ILogger<TicketPrinter> logger, string printerApiKey) : ITicketPrinter
{
    public void Print(string seatInfo)
        => logger.LogInformation("Printing {Seat} with key {Key}", seatInfo, printerApiKey);
}

public interface ITicketPrinterFactory
{
    ITicketPrinter Create(string printerApiKey);
}

public sealed class TicketPrinterFactory(IServiceProvider sp) : ITicketPrinterFactory
{
    public ITicketPrinter Create(string printerApiKey)
        => ActivatorUtilities.CreateInstance<TicketPrinter>(sp, printerApiKey);
}
```
- **Why it works well:** `ActivatorUtilities` automatically resolves `ILogger<TicketPrinter>` from the DI container while passing your runtime `printerApiKey` directly to the constructor. Every created instance is guaranteed to be valid immediately (no risk of forgetting to call `Init()`).

### Approach C: Interface Factory vs. `Func<T>` Delegate Factory
You can register `Func<string, IPaymentGateway>` in DI, but an **explicit Interface Factory** is generally preferred in production code:

| Aspect | `Func<TKey, TService>` | Explicit Interface Factory (`IPaymentGatewayFactory`) |
| --- | --- | --- |
| **Readability** | Unclear parameter meaning (`Func<string, string, IService>`) | Self-documenting method names and parameter types |
| **Error Handling** | Often throws raw exceptions from lambdas | Can return typed `Result<T>` or domain errors cleanly |
| **Testability** | Awkward to mock multiple overloads | Easy to mock/stub with standard testing libraries |
| **`ValidateOnBuild`** | Dependencies hidden inside `sp => ...` lambdas are invisible at build time | Clearer DI boundary and easier to audit |

---

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Keeps `IServiceProvider` out of domain/core services (avoids Service Locator leak) | Adds an extra interface + factory class compared to direct injection |
| Instantiates only the exact service needed at runtime (better memory/CPU) | Dynamic keyed lookups inside the factory still need integration tests to verify every key is registered |
| Supports runtime constructor arguments cleanly via `ActivatorUtilities` | Can be overused if simple direct injection would have sufficed |
| Centralizes selection logic, validation, and fallback handling in one place | — |

---

## 4. Best Practices & When to Use
- **Use a Factory + Keyed Services together** when a caller chooses one of several fixed implementations at runtime (payment gateways, notification channels, storage providers).
- **Use `ActivatorUtilities.CreateInstance`** when constructors require runtime data (API keys, tenant IDs, file paths) alongside DI-managed services.
- **Keep the factory thin:** A factory should only select, validate, and construct objects—never embed business workflow logic inside it.
- **Avoid injecting `IServiceProvider` into business services:** Isolate `IServiceProvider` strictly inside adapter-layer factories.
