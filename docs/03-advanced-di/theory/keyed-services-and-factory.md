[Home](../../../README.md) / [KPI 3](../README.md) / **Keyed Services & Factory Pattern**

# Keyed Services & Factory Pattern with DI

## 1. Keyed Services
Keyed Services allow registering multiple different implementations for the same interface and distinguishing them by a **key** (typically a `string` or `enum`).

```csharp
// 1. Register in Program.cs
builder.Services.AddKeyedScoped<IPaymentGateway, MomoGateway>("momo");
builder.Services.AddKeyedScoped<IPaymentGateway, VnpayGateway>("vnpay");

// 2. Usage
// Option A: Static injection using [FromKeyedServices]
app.MapPost("/pay/momo", ([FromKeyedServices("momo")] IPaymentGateway gateway) =>
{
    return gateway.ProcessPayment();
});

// Option B: Dynamic resolution based on user selection
app.MapPost("/pay/{provider}", (string provider, IServiceProvider sp) =>
{
    var gateway = sp.GetRequiredKeyedService<IPaymentGateway>(provider);
    return gateway.ProcessPayment();
});
```

---

## 2. Factory Pattern with DI
Instead of injecting `IService` directly, you inject an `IServiceFactory` (or a `Func<...>` delegate) responsible for creating the object at **runtime**.

**Why use it:** Solves two major limitations of standard DI:
1. Passing dynamic parameters generated at runtime into a class constructor.
2. Controlling the exact moment of instantiation or managing an independent lifetime.

### Practical Example (`ActivatorUtilities.CreateInstance`)
```csharp
public class TicketPrinter : ITicketPrinter
{
    private readonly ILogger<TicketPrinter> _logger;
    private readonly string _printerApiKey;

    public TicketPrinter(ILogger<TicketPrinter> logger, string printerApiKey)
    {
        _logger = logger;
        _printerApiKey = printerApiKey;
    }

    public void Print(string seatInfo)
    {
        _logger.LogInformation("Sending print job for seat {Seat} with key {Key}", seatInfo, _printerApiKey);
    }
}
```

```csharp
public interface ITicketPrinterFactory
{
    ITicketPrinter Create(string printerApiKey);
}

public class TicketPrinterFactory(IServiceProvider sp) : ITicketPrinterFactory
{
    public ITicketPrinter Create(string printerApiKey)
    {
        // ActivatorUtilities is built into .NET:
        // - Needs ILogger? Automatically resolves it from the DI Container (sp).
        // - Needs string printerApiKey? Passes the exact runtime argument you supplied.
        return ActivatorUtilities.CreateInstance<TicketPrinter>(sp, printerApiKey);
    }
}
```

```csharp
public class BookingService(
    ITicketPrinterFactory printerFactory,
    ICinemaRepository cinemaRepo)
{
    public async Task ConfirmBookingAsync(int cinemaId, string seatInfo)
    {
        var apiKey = await cinemaRepo.GetPrinterApiKeyAsync(cinemaId);

        // Create TicketPrinter on demand at runtime using the factory
        var printer = printerFactory.Create(apiKey);
        printer.Print(seatInfo);
    }
}
```

---

## 3. Keyed Services vs. Factory Pattern: Quick Selection Guide
The core difference lies in **when initialization data is known** and **how complex the selection logic is**:
- **Keyed Services** act as a static lookup table keyed by a single fixed identifier.
- **Factory Pattern** handles complex branching logic or assembles constructors that require runtime-generated parameters.

**Quick rules of thumb:**
- **Use Keyed Services** when the set of providers/formats is fixed (e.g., Email/SMS, Local/S3, statically configured MoMo/VNPay), selection relies on a single key, and dynamic data only needs to be passed into methods rather than the constructor.
- **Use Factory + DI** when the constructor itself requires parameters produced at runtime (multi-tenant setups, SDKs requiring a dynamic connection string or API key on creation), or when selection logic has multiple conditions reused across the app.
- **Combine both (most common in real projects):** Register concrete classes cleanly with `AddKeyed...` in `Program.cs` (eliminating `switch/case` blocks), then wrap them behind a thin Factory to centralize validation/selection logic and keep controllers/services clean and easy to test.
