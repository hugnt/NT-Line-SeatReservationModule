[← Back to Home](../../README.md)

# KPI 1: API Contracts, Resilience & Integration Testing

This document explains how `SeatReservation.API` designs, protects, documents, and tests its HTTP contracts across `v1` and `v2`, and how `SeatReservation.UI` consumes them.

---

## 1. API Versioning (`v1` Deprecated/Sunset vs `v2`)

### 1.1. Implementation & Execution Flow
API versioning is configured in [`Adapters/In/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/In/ServiceRegistration.cs) using `Asp.Versioning.Http` and `UrlSegmentApiVersionReader` (`/api/v{version:apiVersion}/...`). Supported versions are centralized in [`ApiVersions.cs`](../../SeatReservation.API/Adapters/In/Endpoints/ApiVersions.cs), and all `IEndpoint` implementations are auto-discovered and mounted under the versioned route group in [`EndpointExtensions.cs`](../../SeatReservation.API/Adapters/In/Endpoints/EndpointExtensions.cs).

**How Minimal API versioning is handled:**
1. **Adding a new version applies to all endpoints by default:** [`EndpointExtensions.cs`](../../SeatReservation.API/Adapters/In/Endpoints/EndpointExtensions.cs) creates a single shared group (`app.MapGroup("api/v{version:apiVersion}").WithApiVersionSet(apiVersionSet)`) from `ApiVersions.All`. Any endpoint that does **not** call `.MapToApiVersion(...)`—such as [`GetSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Seats/GetSeatsEndpoint.cs), [`GetSeatTypesEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Seats/GetSeatTypesEndpoint.cs), [`ReleaseReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/ReleaseReservationEndpoint.cs), and [`GetTicketEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/GetTicketEndpoint.cs)—automatically supports every version registered in `ApiVersions.All`.
2. **One endpoint with 2 versions and 2 separate handlers:** When the same route has breaking contract or behavior changes between versions—such as [`HoldSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/HoldSeatsEndpoint.cs), [`ConfirmReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/ConfirmReservationEndpoint.cs), and [`GetReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/GetReservationEndpoint.cs)—map the route twice on the group and bind each handler explicitly with `.MapToApiVersion(ApiVersions.V1)` and `.MapToApiVersion(ApiVersions.V2)`:
   - **`v1`:** Accepts a single seat (`HoldSeatRequestV1` with `seatId` restricted to rows `A`–`H`) and confirms payment with `PaymentProvider.Cash` by default.
   - **`v2`:** Accepts multiple seats (`HoldSeatRequestV2` with `seatIds`, including paired `Sweetbox` seats in row `I`) and lets clients choose `PaymentProvider` (`Momo`, `Vnpay`, `Cash`) plus optional `contactInfo`.
3. **Endpoint available only in `v2` (or a specific version):** Map a single handler and chain `.MapToApiVersion(ApiVersions.V2)` without mapping `V1`. Requests to `/api/v2/...` succeed, while `/api/v1/...` is rejected because that route is not mapped to `v1`.
4. **Deprecation & Sunset headers:** `ApiVersions.V1` (`1.0`) is marked deprecated via `.HasDeprecatedApiVersion(version)` with a sunset policy (`2027-06-01`), while `ApiVersions.V2` (`2.0`) is the default active version. With `ReportApiVersions = true`, every response emits `api-supported-versions` and `api-deprecated-versions`, and `v1` responses also emit the `Sunset` header.

**Example `v1` response headers:**
```http
HTTP/1.1 201 Created
api-supported-versions: 2.0
api-deprecated-versions: 1.0
Sunset: Tue, 01 Jun 2027 00:00:00 GMT
```

### 1.2. Theory Reference
> 📖 Read [API Versioning Theory](./theory/api-versioning.md) — Learn URL/header/query versioning strategies, deprecation signaling, and RFC 8594 Sunset headers.
>
> 🔗 External Reference: [API Versioning in ASP.NET Core — Milan Jovanović](https://milanjovanovic.tech/blog/api-versioning-in-aspnetcore)

---

## 2. HATEOAS (`_links` & Dynamic UI Rendering)

### 2.1. Implementation & Execution Flow
Hypermedia links are modeled by [`HateoasLink.cs`](../../SeatReservation.API/Adapters/In/Contracts/Shared/HateoasLink.cs), [`SeatLinks.cs`](../../SeatReservation.API/Adapters/In/Contracts/Seats/SeatLinks.cs), and [`ReservationLinks.cs`](../../SeatReservation.API/Adapters/In/Contracts/Reservations/ReservationLinks.cs). Null links are omitted from JSON via `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`.

**Runtime flow:**
1. [`GetSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Seats/GetSeatsEndpoint.cs) calls [`SeatLinkBuilder.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Seats/SeatLinkBuilder.cs) to attach `self`, `seat-types`, and `hold-seats` links scoped to the active `ApiVersion`.
2. [`HoldSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/HoldSeatsEndpoint.cs) and [`GetReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/GetReservationEndpoint.cs) call `ReservationLinkBuilder.ForHold(...)` when a reservation is `Locked`, exposing `self`, `confirm-payment`, and `release-seat`.
3. Once confirmed in [`ConfirmReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/ConfirmReservationEndpoint.cs), `ReservationLinkBuilder.ForInvoice(...)` replaces those actions with `self` and `download-eticket`.
4. On the frontend, [`reservationApi.ts`](../../SeatReservation.UI/src/services/reservationApi.ts) and [`httpClient.ts`](../../SeatReservation.UI/src/services/httpClient.ts) (`followLink`) validate that each `href` stays under `/api/` and execute the server-supplied `method` and `href`.
5. [`CheckoutPanel.tsx`](../../SeatReservation.UI/src/components/CheckoutPanel.tsx) reads `_links` (`confirm-payment`, `release-seat`, `download-eticket`) to decide which action buttons to render and uses each link's `title` for the button label.

**Example `_links` state transition (`Locked` → `Confirmed`):**
```json
// Locked reservation (_links)
{
  "self": { "href": "/api/v2/reservations/<id>", "method": "GET" },
  "confirm-payment": { "href": "/api/v2/reservations/<id>/confirm", "method": "POST", "title": "Xác nhận thanh toán" },
  "release-seat": { "href": "/api/v2/reservations/<id>", "method": "DELETE", "title": "Hủy giữ ghế" }
}

// Confirmed reservation (_links)
{
  "self": { "href": "/api/v2/reservations/<id>", "method": "GET" },
  "download-eticket": { "href": "/api/v2/reservations/<id>/ticket", "method": "GET", "title": "Tải vé điện tử" }
}
```

### 2.2. Theory Reference
> 📖 Read [HATEOAS Theory](./theory/hateoas.md) — Understand hypermedia-driven state machines and how `_links` decouple UI clients from hardcoded routes.

---

## 3. Rate Limiting

### 3.1. Implementation & Execution Flow
Rate limiting is registered in [`Adapters/In/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/In/ServiceRegistration.cs), enabled in [`Program.cs`](../../SeatReservation.API/Program.cs) via `app.UseRateLimiter()`, and configured with constants from [`RateLimitPolicies.cs`](../../SeatReservation.API/Adapters/In/Endpoints/RateLimitPolicies.cs).

**Runtime flow:**
1. [`HoldSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/HoldSeatsEndpoint.cs) applies `.RequireRateLimiting(RateLimitPolicies.HoldSeats)` to both `v1` and `v2` `POST /reservations`.
2. When a request arrives, the policy extracts a partition key from the `X-Guest-Id` header ([`ApiHeaders.cs`](../../SeatReservation.API/Adapters/In/Contracts/Shared/ApiHeaders.cs)), falling back to the client IP address or `"anonymous"`.
3. Each partition uses a `FixedWindowRateLimiter` allowing **10 permits per 1-minute window** (`QueueLimit = 0`).
4. Requests beyond the limit are immediately rejected with `429 Too Many Requests` (`opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests`).

**Policy configuration snippet (`RateLimitPolicies.cs`):**
```csharp
public const string HoldSeats = "hold-seats";
public const int PermitLimit = 10;
public const int QueueLimit = 0;
public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
```

### 3.2. Theory Reference
> 📖 Read [Rate Limiting Theory](./theory/rate-limiting.md) — Compare Fixed Window, Sliding Window, Token Bucket, and Concurrency limiters.

---

## 4. Idempotency Keys

### 4.1. Implementation & Execution Flow
Idempotency is implemented as an ASP.NET Core `IEndpointFilter` in [`IdempotencyFilter.cs`](../../SeatReservation.API/Adapters/In/Filters/IdempotencyFilter.cs) backed by Redis (`IConnectionMultiplexer`).

**Runtime flow:**
1. Both [`HoldSeatsEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/HoldSeatsEndpoint.cs) and [`ConfirmReservationEndpoint.cs`](../../SeatReservation.API/Adapters/In/Endpoints/Reservations/ConfirmReservationEndpoint.cs) attach `.AddEndpointFilter<IdempotencyFilter>()` to their `v1` and `v2` routes.
2. On every request, `IdempotencyFilter` checks the `Idempotency-Key` header (`ApiHeaders.IdempotencyKey`). If omitted, the request proceeds normally.
3. If present, it looks up the Redis key `idempotency:{requestPath}:{keyHeader}`:
   - **Cache Hit:** Immediately returns the stored JSON body and status code without re-running the endpoint, and sets `X-Idempotency-Replay: true`.
   - **Cache Miss:** Executes the endpoint (`await next(context)`). If the response is a `2xx` `IValueHttpResult`, it serializes `{ statusCode, bodyJson }` into Redis with a **5-minute TTL**.
4. In `SeatReservation.UI`, [`reservationApi.ts`](../../SeatReservation.UI/src/services/reservationApi.ts) automatically generates a UUID `Idempotency-Key` for hold and confirm calls.

**Example replay headers:**
```http
# Request
POST /api/v2/reservations/<id>/confirm
X-Guest-Id: guest-123
Idempotency-Key: 7c9e6679-7425-40de-944b-e07fc1f90ae7

# Second Response (Replayed from Redis)
HTTP/1.1 200 OK
X-Idempotency-Replay: true
```

### 4.2. Theory Reference
> 📖 Read [Idempotency Theory](./theory/idempotency.md) — Learn how idempotency keys prevent duplicate charges and double bookings on network retries.

---

## 5. Schema Validation & OpenAPI / Swagger UI

### 5.1. Implementation & Execution Flow
Validation follows a **two-tier strategy** aligned with Hexagonal Architecture, with shared error messages centralized in [`ValidationMessages.cs`](../../SeatReservation.API/Core/Errors/ValidationMessages.cs):

- **API / Inbound Layer (Simple Schema Validation with DataAnnotations):** Request DTOs validate basic payload shape and field-level constraints using attributes:
  - [`HoldSeatRequestV1.cs`](../../SeatReservation.API/Adapters/In/Contracts/Reservations/HoldSeatRequestV1.cs): `[Required]` and `[RegularExpression("^[A-Ha-h][1-8]$")]` for single-seat `v1` requests.
  - [`HoldSeatRequestV2.cs`](../../SeatReservation.API/Adapters/In/Contracts/Reservations/HoldSeatRequestV2.cs): `[Required]` and `[MinLength(1)]` on `SeatIds`.
  - [`ConfirmReservationRequest.cs`](../../SeatReservation.API/Adapters/In/Contracts/Reservations/ConfirmReservationRequest.cs): `[EnumDataType(typeof(PaymentProvider))]` and `[MaxLength(200)]` on `ContactInfo`.
- **Core / Domain Layer (Complex Business Validation with FluentValidation):** Richer domain rules live in [`HoldSeatsValidator.cs`](../../SeatReservation.API/Core/Validators/HoldSeatsValidator.cs), registered via `services.AddValidatorsFromAssemblyContaining<HoldSeatsValidator>()` in [`Core/ServiceRegistration.cs`](../../SeatReservation.API/Core/ServiceRegistration.cs), and executed by [`ReservationService.cs`](../../SeatReservation.API/Core/Services/ReservationService.cs) before locking any seat:
  - `GuestId` must be non-empty.
  - `SeatIds` must contain 1 to 8 seats (`MaxSeatsPerBooking = 8`), each matching `^[A-Ia-i][1-8]$`.
  - `ValidateSweetboxPairs` enforces that row `I` (`Sweetbox`) seats are always booked in adjacent pairs (`I1`+`I2`, `I3`+`I4`, `I5`+`I6`, `I7`+`I8`).

**Error mapping & OpenAPI runtime flow:**
1. Validation and domain failures return a typed [`Result`](../../SeatReservation.API/Core/Common/Result.cs), converted to RFC 7807 `ProblemDetails` by [`ResultExtensions.cs`](../../SeatReservation.API/Adapters/In/Endpoints/ResultExtensions.cs) (`400`, `403`, `404`, `409`). Unhandled `ValidationException` instances are also mapped to `400 ProblemDetails` by [`GlobalExceptionHandler.cs`](../../SeatReservation.API/Adapters/In/Filters/GlobalExceptionHandler.cs).
2. OpenAPI documents are generated per version via `services.AddOpenApi(segment)` in [`Adapters/In/ServiceRegistration.cs`](../../SeatReservation.API/Adapters/In/ServiceRegistration.cs) and exposed in `Development` via `app.MapOpenApi()` and `app.UseSwaggerUI(...)` at `/swagger` in [`Program.cs`](../../SeatReservation.API/Program.cs) (`/openapi/v2.json` and `/openapi/v1.json`).

**Example `400 ProblemDetails` for an unpaired Sweetbox seat (`["I1"]`):**
```json
{
  "title": "Validation.Generic",
  "status": 400,
  "detail": "Ghế đôi Sweetbox (hàng I) phải được chọn theo cặp liền kề (VD: I1-I2, I3-I4)."
}
```

### 5.2. Theory Reference
> 📖 Read [Validation & OpenAPI Theory](./theory/validation-and-openapi.md) — Explore RFC 7807 ProblemDetails, FluentValidation vs DataAnnotations, and OpenAPI contract tooling.

---

## 6. Integration Tests

### 6.1. Implementation & Execution Flow
End-to-end integration tests live in [`SeatReservation.IntegrationTests`](../../SeatReservation.IntegrationTests/SeatReservation.IntegrationTests.csproj) using **xUnit** and **Aspire.Hosting.Testing**.

**Runtime flow:**
1. [`AspireAppFixture.cs`](../../SeatReservation.IntegrationTests/Fixtures/AspireAppFixture.cs) boots the real `SeatReservation.AppHost` with `--DISABLE_FRONTEND=true` and `DisableDashboard = true`, waiting until both `redis-cache` and `dotnet-apiservice` report healthy.
2. All 6 test classes share the fixture via `[Collection(AspireCollection.Name)]` ([`AspireCollection.cs`](../../SeatReservation.IntegrationTests/Fixtures/AspireCollection.cs)) and send HTTP requests using [`HttpClientExtensions.cs`](../../SeatReservation.IntegrationTests/Helpers/HttpClientExtensions.cs):
   - [`HealthCheckTests.cs`](../../SeatReservation.IntegrationTests/Tests/HealthCheckTests.cs): Verifies `/health` and `/alive` return `200 OK`.
   - [`SeatMapTests.cs`](../../SeatReservation.IntegrationTests/Tests/SeatMapTests.cs): Checks all 72 seats on `v1`/`v2` and immediate cache invalidation after hold/release.
   - [`HoldSeatsTests.cs`](../../SeatReservation.IntegrationTests/Tests/HoldSeatsTests.cs): Tests concurrent race (`201` + `409`), atomic all-or-nothing locking, rate-limit `429`, invalid payloads (`I1`, `Z9`, 9 seats → `400`), and 5-minute TTL.
   - [`IdempotencyTests.cs`](../../SeatReservation.IntegrationTests/Tests/IdempotencyTests.cs): Verifies `Idempotency-Key` replay (`X-Idempotency-Replay: true`) on both hold and confirm endpoints.
   - [`ReservationLifecycleTests.cs`](../../SeatReservation.IntegrationTests/Tests/ReservationLifecycleTests.cs): Follows HATEOAS `_links` across `Momo`, `Vnpay`, and `Cash`, plus release (`204`), forbidden guest (`403`), and missing IDs (`404`).
   - [`VersioningV1Tests.cs`](../../SeatReservation.IntegrationTests/Tests/VersioningV1Tests.cs): Checks `api-deprecated-versions` and `Sunset` headers, default `Cash` payment, and `v1` e-ticket download.

**Run command:**
```bash
dotnet test SeatReservation.IntegrationTests
```

### 6.2. Theory Reference
> 📖 Read [Integration Testing Theory](./theory/integration-testing.md) — Understand real-dependency integration tests vs mocks, test fixtures, and contract verification.

---

## Quick Verification / Demo

1. **Swagger UI & Versioning:** Open `https://localhost:7295/swagger` (or the API URL from the Aspire Dashboard), switch between `SeatReservation API v2` and `SeatReservation API v1 (Deprecated)`, and invoke `GET /api/v1/seats` to inspect `api-deprecated-versions` and `Sunset` headers.
   <!-- TODO: Add screenshot ../assets/kpi1-swagger-v1-v2.png -->
2. **HATEOAS & Checkout Flow:** Open the React UI (`http://localhost:5173`), select seats, hold them, and open the **Dev / Aspire Lab** drawer to inspect the live `_links` JSON as it transitions from `Locked` (`confirm-payment`, `release-seat`) to `Confirmed` (`download-eticket`).
   <!-- TODO: Add screenshot ../assets/kpi1-hateoas-devlab.png -->
3. **Chaos Scenarios in Dev Lab:** Inside the **Dev / Aspire Lab** drawer, run **Test 409 Conflict**, **Test Idempotency (3x)** (while holding a seat), and **Test Rate Limit (8x)**, then inspect the **5 request gần nhất** log.
   <!-- TODO: Add screenshot ../assets/kpi1-chaos-tests.png -->
4. **Automated Test Suite:** Run `dotnet test SeatReservation.IntegrationTests` and confirm all integration tests pass against the live Aspire Redis + API stack.
