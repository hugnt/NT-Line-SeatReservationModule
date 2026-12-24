using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;
using System.Text.Json;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisSeatCache(IConnectionMultiplexer redis) : ISeatCache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private const string CacheKey = "cinema:seatmap:cache";

    public async Task<SeatMap?> GetAsync(CancellationToken ct = default)
    {
        var json = await _db.StringGetAsync(CacheKey);
        return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize<SeatMap>(json.ToString());
    }

    public Task SetAsync(SeatMap seatMap, TimeSpan ttl, CancellationToken ct = default)
        => _db.StringSetAsync(CacheKey, JsonSerializer.Serialize(seatMap), (Expiration)ttl);

    public Task InvalidateAsync(CancellationToken ct = default)
        => _db.KeyDeleteAsync(CacheKey);
}