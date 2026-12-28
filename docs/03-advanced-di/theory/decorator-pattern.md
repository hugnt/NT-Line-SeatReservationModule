[Home](../../../README.md) / [KPI 3](../README.md) / **Decorator Pattern**

# Decorator Pattern with DI

## 1. Concept & Purpose
The **Decorator Pattern** is a design pattern that dynamically extends or modifies an object's behavior at runtime without altering the structure of other objects of the same class. It wraps a core service inside one or more wrapper classes (**Decorators**) that implement the exact same interface, adding cross-cutting behaviors—such as **Caching, Logging, Validation, Retry, or Metrics**—before or after invoking the original method.

**Key benefit:** Strictly follows the **Open/Closed Principle (SOLID)**—you can add infrastructure capabilities around a service without modifying a single line of code inside the core business class.

---

## 2. Practical Example (Wrapping Redis Cache Around a Seat Service)
The built-in .NET DI Container does not include an `AddDecorator` method out of the box, so .NET developers commonly use the **Scrutor** NuGet package:

```csharp
// 1. Core service (focused strictly on querying the database)
public class SeatService(AppDbContext db) : ISeatService
{
    public async Task<List<Seat>> GetSeatsAsync(int showtimeId)
        => await db.Seats.Where(s => s.ShowtimeId == showtimeId).ToListAsync();
}

// 2. Decorator class (wraps ISeatService to add Redis caching)
public class CachedSeatService(ISeatService inner, IDistributedCache cache) : ISeatService
{
    public async Task<List<Seat>> GetSeatsAsync(int showtimeId)
    {
        var key = $"seats:{showtimeId}";
        var cached = await cache.GetStringAsync(key);
        if (cached is not null)
            return JsonSerializer.Deserialize<List<Seat>>(cached)!;

        // Cache miss -> call the inner core service to load from DB, then store in cache
        var seats = await inner.GetSeatsAsync(showtimeId);
        await cache.SetStringAsync(key, JsonSerializer.Serialize(seats));
        return seats;
    }
}

// 3. Registration in Program.cs (using Scrutor)
builder.Services.AddScoped<ISeatService, SeatService>();
builder.Services.Decorate<ISeatService, CachedSeatService>();
```
