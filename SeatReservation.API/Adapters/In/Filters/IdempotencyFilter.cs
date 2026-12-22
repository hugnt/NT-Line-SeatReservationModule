using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using StackExchange.Redis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Filters;

public sealed class IdempotencyFilter(IConnectionMultiplexer redis) : IAsyncActionFilter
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

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var keyHeader = context.HttpContext.Request.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(keyHeader))
        {
            await next();
            return;
        }

        var redisKey = $"idempotency:{context.HttpContext.Request.Path}:{keyHeader}";
        var cachedRaw = await _db.StringGetAsync(redisKey);

        if (!cachedRaw.IsNullOrEmpty)
        {
            var cached = JsonSerializer.Deserialize<CachedResponse>(cachedRaw.ToString())!;
            context.HttpContext.Response.Headers["X-Idempotency-Replay"] = "true";
            context.Result = new ContentResult
            {
                StatusCode = cached.StatusCode,
                Content = cached.BodyJson,
                ContentType = "application/json"
            };
            return;
        }

        var executed = await next();
        if (executed.Exception is null && executed.Result is ObjectResult objResult)
        {
            var statusCode = objResult.StatusCode ?? StatusCodes.Status200OK;
            if (statusCode is >= 200 and < 300)
            {
                var payload = new CachedResponse
                {
                    StatusCode = statusCode,
                    BodyJson = JsonSerializer.Serialize(objResult.Value, JsonOptions)
                };
                await _db.StringSetAsync(redisKey, JsonSerializer.Serialize(payload), (Expiration)KeyTtl);
            }
        }
    }
}