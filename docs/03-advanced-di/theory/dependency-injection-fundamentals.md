[Home](../../../README.md) / [KPI 3](../README.md) / **Dependency Injection Fundamentals & Special Cases**

# Dependency Injection: Fundamentals, Lifetimes & Special Cases

> **Reference:** [Overview of Dependency Injection & Using DI in ASP.NET Core (Viblo)](https://viblo.asia/p/tong-quan-ve-dependency-injection-su-dung-dependency-injection-trong-aspnet-core-YWOZrG67lQ0)

To understand **Dependency Injection (DI)** properly, you first need to understand **Dependency Inversion** and the **Inversion of Control (IoC)** pattern.

---

## 1. Dependency Inversion Principle (DIP)
This is the final principle in **SOLID**:
- High-level modules should not depend on low-level modules. Both should depend on abstractions.
- Abstractions (interfaces) should not depend on details; details should depend on abstractions. Classes should communicate through interfaces rather than concrete implementations.
  - *Design rule:* An interface must not expose methods whose parameters or return types are tied to a specific third-party library's models—it should stay general so any implementation can adapt to it.
- In traditional code, high-level modules directly instantiate and call low-level modules, creating tight coupling: whenever a low-level module changes, the high-level module must also change. Following Dependency Inversion breaks that tight coupling.

---

## 2. Inversion of Control (IoC)
**Inversion of Control** shifts responsibility for creating objects, managing their lifetimes, or controlling execution flow away from your application code to an external component—typically a **Framework** or **IoC Container**. Instead of each class searching for and constructing the tools it needs, a central manager (**DI Container**) handles all wiring, assembly, and cleanup.

IoC is a design pattern created to help code follow the Dependency Inversion Principle. It can be implemented in several ways—such as `ServiceLocator`, `Event`, `Delegate`, and **Dependency Injection**.

---

## 3. Types of Dependency Injection
- **Constructor Injection:** Dependencies are supplied to a class through its constructor.
- **Setter Injection:** Dependencies are passed into a class through setter methods or assigned directly to properties from outside the class (instantiated externally rather than calling `new` inside the consuming method).

---

## 4. Service Lifetimes & Nested-Lifetime Special Cases

### 4.1. Singleton (1 single instance for the entire application)
Used for services that are expensive to initialize, need to share data server-wide, or do not vary per user. **Mandatory requirement:** must be **thread-safe**.
- **Configuration & Logging (`IConfiguration`, `ILogger<T>`):** Reads `appsettings.json` once and shares it everywhere.
- **In-Memory Cache (`IMemoryCache`):** Must be Singleton so different requests can read the same cached entries.
- **Multiplexer / Pooled Infrastructure Connections:** E.g., `IConnectionMultiplexer` (Redis), `MongoClient` (MongoDB), RabbitMQ connections, or `IHttpClientFactory`. These manage internal connection pools and are very heavy to recreate.
- **Thread-Safe Third-Party API SDKs:** Such as `SendGridClient`, `AmazonS3Client`, or `StripeClient`.
- **Background Services (`BackgroundService` / `IHostedService`):** Continuous background tasks such as cleaning up expired seat holds after 5 minutes or sending periodic notifications.
- **SignalR Context (`IHubContext<THub>`):** Allows external services to push real-time notifications from the server to clients.
- **Global Shared State:** E.g., a service holding a `ConcurrentDictionary` to count online users or store system-wide feature flags.

### 4.2. Scoped (1 instance per HTTP Request)
This is the most common lifetime in ASP.NET Core (usually covering most custom business classes). Everything shared within a single request for User A—yet completely isolated from User B—belongs here.
- **Database Context (`AppDbContext` in EF Core):** EF Core tracks entity changes (`ChangeTracker`) and manages the DB connection for the duration of a request. Using Scoped allows multiple services in the same request to share one transaction and automatically disposes the connection when the request ends.
- **Repository & Unit of Work (`ISeatRepository`, `IUnitOfWork`):** Because they inject `AppDbContext` directly, they must also be Scoped.
- **Business Services (`IBookingService`, `IPaymentService`, `IOrderService`):** Handle core business flows and coordinate across multiple repositories or `DbContext`.
- **Current User Context (`ICurrentUserService`):** Reads `UserId`, `Role`, and `TenantId` from the JWT token in `HttpContext` for use throughout the request.

### 4.3. Transient (New instance every time it is requested)
Used for lightweight, stateless, or non-thread-safe services where each caller should receive a clean, independent instance.
- **Typed `HttpClient` (registered via `AddHttpClient<IMomoClient, MomoClient>()`):** .NET registers Typed Clients as Transient by default so headers/cookies do not leak between calls, while still reusing underlying network connections through `IHttpClientFactory`.
- **Plain Email/SMS Senders (SMTP / MailKit):** Avoids thread conflicts on `SmtpClient` when multiple users send emails concurrently.
- **Validators & Mappers (if not configured as Singleton):** Such as FluentValidation input validators or small data mappers.
- **Independent Helpers / Utilities:** QR code generators, PDF/Excel exporters, password hashers (`IPasswordHasher`), and ticket price calculators.

### 4.4. Nested Lifetimes (Special Cases & Captive Dependencies)
**Core Rule:** *"A child dependency must live at least as long as its parent."* Never inject a shorter-lived service directly into a longer-lived service—especially never inject **Scoped** or **Transient** directly into a **Singleton**.

If you violate this rule, a child service that should have been disposed is held in the parent's constructor and forced to live as long as the parent (**Captive Dependency**). This leads to thread-safety conflicts, stale data, and memory leaks.
- A **Singleton** should only inject other **Singletons** (to call shorter-lived services, go through `IServiceScopeFactory` or a Factory).
- **Scoped** and **Transient** services can safely inject all 3 lifetimes, provided no Singleton above them captures them.

**How to handle cases where a Singleton MUST call a shorter-lived service:**

- **Approach 1 — Use `IServiceScopeFactory` (when a Singleton needs a Scoped service):**
  For example, a `BackgroundService` cleaning up expired holds needs `AppDbContext`. Instead of injecting `AppDbContext`, inject `IServiceScopeFactory` (which is itself a Singleton) and create a temporary scope per run:
  ```csharp
  using var scope = scopeFactory.CreateScope();
  var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
  ```

- **Approach 2 — Use a Factory / `Func<T>` (when a Singleton needs a Transient service):**
  Instead of injecting `ISmtpSender` (Transient) directly into a Singleton, inject `Func<ISmtpSender>` or an `ISmtpSenderFactory` so each email operation creates a fresh instance and disposes of it when finished.

- **Approach 3 — Enable Automatic Startup Validation:**
  ASP.NET Core enables scope validation by default in `Development`. To guarantee that any invalid nesting (even 3–4 levels deep) is caught immediately at startup in `Program.cs` instead of failing at runtime on a live request, enable it explicitly:
  ```csharp
  builder.Host.UseDefaultServiceProvider(options =>
  {
      options.ValidateScopes = true;  // Strictly blocks Singleton -> Scoped
      options.ValidateOnBuild = true; // Scans the entire DI graph on startup
  });
  ```

---

## 5. How the DI Container Works (3 Phases)

.NET provides a built-in **DI Container** (IoC Container) that operates in 3 phases:

### Phase 1: Registration (At App Startup)
In `Program.cs`, you register mappings telling the container: *"When someone asks for Interface A, provide Class B."*
```csharp
// Register mappings in IServiceCollection
builder.Services.AddScoped<IEmailSender, SendGridEmailSender>();
builder.Services.AddScoped<IBookingService, BookingService>();

// Build the DI Container (IServiceProvider)
var app = builder.Build();
```
> *Note:* At this stage, no service instances are constructed yet (unless you pass a pre-created instance). The container only stores the blueprint.

### Phase 2: Recursive Resolution & Injection (When a Request Arrives)
When a user calls `POST /api/bookings`, ASP.NET Core needs to instantiate `BookingController`:
1. The DI Container inspects `BookingController`'s constructor and sees it requires `IBookingService`.
2. It looks up `IBookingService` → `BookingService`.
3. It inspects `BookingService`'s constructor and sees it requires `IEmailSender`.
4. It looks up `IEmailSender` → `SendGridEmailSender`, which has no further dependencies.
5. It constructs the dependency graph bottom-up:
   `SendGridEmailSender` → injected into `BookingService` → injected into `BookingController`.

The entire object chain is created automatically without writing a single `new` keyword.

### Phase 3: Lifetime Management & Disposal
The DI Container tracks how long each object should live and automatically calls `Dispose()` when its scope or the application ends, preventing memory leaks.
