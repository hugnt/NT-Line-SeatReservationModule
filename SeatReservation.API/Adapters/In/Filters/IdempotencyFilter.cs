using SeatReservation.API.Adapters.In.Contracts.Shared;
using StackExchange.Redis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Filters;

public sealed class IdempotencyFilter(IConnectionMultiplexer redis) : IEndpointFilter
{
    private readonly IDatabase _db = redis.GetDatabase();
    private static readonly TimeSpan KeyTtl = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class CachedResponse
    {
        public int StatusCode { get; set; }
        public string BodyJson { get; set; } = string.Empty;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var keyHeader = context.HttpContext.Request.Headers[ApiHeaders.IdempotencyKey].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(keyHeader))
        {
            return await next(context);
        }

        var redisKey = $"idempotency:{context.HttpContext.Request.Path}:{keyHeader}";
        var cachedRaw = await _db.StringGetAsync(redisKey);

        if (!cachedRaw.IsNullOrEmpty)
        {
            var cached = JsonSerializer.Deserialize<CachedResponse>(cachedRaw.ToString())!;
            context.HttpContext.Response.Headers[ApiHeaders.IdempotencyReplay] = "true";
            return Results.Content(cached.BodyJson, "application/json", statusCode: cached.StatusCode);
        }

        var result = await next(context);

        if (result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 } statusResult
            && result is IValueHttpResult valueResult)
        {
            var payload = new CachedResponse
            {
                StatusCode = statusResult.StatusCode.Value,
                BodyJson = JsonSerializer.Serialize(valueResult.Value, JsonOptions)
            };
            await _db.StringSetAsync(redisKey, JsonSerializer.Serialize(payload), (Expiration)KeyTtl);
        }

        return result;
    }
}
