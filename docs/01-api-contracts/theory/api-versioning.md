[Home](../../../README.md) / [KPI 1](../README.md) / **API Versioning**

# API Versioning Strategy

## 1. Why Is It Needed?
- A new API version is needed whenever there is a change to the request or response body.
- A versioning strategy organizes how new versions are added and marked in a clear, structured way.
- Both old and new versions must be handled because older client code may already be running in production environments where many consumers still rely on it stably.

---

## 2. Versioning Strategies
- **URL Path:** `GET /api/v1/orders`
- **Query String:** `/api/orders?api-version=1.0`
- **Custom HTTP Header:** `X-Api-Version: 1.0` — keeps URIs clean according to REST standards and separates metadata from the path.
- **Media Type:** The most RESTful approach; keeps the URI unchanged and leverages standard HTTP content negotiation (`GET /api/orders` with `Accept: application/json; v=1.0`).

Multiple strategies can also be combined at the same time (for example, supporting both URL Path and Header).

### Example in ASP.NET Core
```csharp
[ApiController]
[ApiVersion(1.0, Deprecated = true)] // Marks v1 as deprecated
[ApiVersion(2.0)]
[Route("api/v{version:apiVersion}/[controller]")]
public class OrdersController : ControllerBase
{
    [HttpGet]
    [MapToApiVersion(1.0)]
    public IActionResult GetV1() => Ok(new { Version = "1.0", Data = "Old format" });

    [HttpGet]
    [MapToApiVersion(2.0)]
    public IActionResult GetV2() => Ok(new { Version = "2.0", Data = "New format" });
}
```

---

## 3. Practical Guidelines
- **Only bump the version on Breaking Changes:** Renaming fields, removing fields, changing data types, or changing behavior/status codes requires moving to `v2`. If you only add optional fields to a JSON response or add new endpoints, keep the current version to avoid bloating the codebase.
- **Split folders/namespaces by version for large APIs:** Instead of packing `[MapToApiVersion]` for both V1 and V2 into a single controller (which quickly becomes messy in large projects), separate them into `Controllers/V1/OrdersController.cs` and `Controllers/V2/OrdersController.cs` with dedicated DTOs.
- **Announce retirement (Deprecation & Sunset):** Always enable `ReportApiVersions = true` and mark older versions with `Deprecated = true`. The library automatically attaches the `api-deprecated-versions` HTTP header (and supports configuring a `SunsetPolicy` to communicate the exact retirement date), giving clients time to migrate.
- **Choose a safe default:** Unless you have special requirements from external partners, **URL Path** (`/api/v1/...`) is usually the most pragmatic choice because it is intuitive, easy to configure in Swagger, easy to route through API Gateways (YARP, Ocelot, Kong), and easy to track in logs.

---

## 4. Further Reading
- [API Versioning in ASP.NET Core — Milan Jovanović](https://milanjovanovic.tech/blog/api-versioning-in-aspnetcore) — Practical walkthrough covering `Asp.Versioning.Http`, Minimal APIs vs Controllers, version readers, and deprecation.
