using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;
using System.Text.Json;

namespace SeatReservation.API.Adapters.Out.Redis;

public abstract class RedisCacheBase(IConnectionMultiplexer redis)
{
    private readonly IDatabase _db = redis.GetDatabase();

    protected async Task<T?> GetByKeyAsync<T>(string key, CancellationToken ct = default)
    {
        var json = await _db.StringGetAsync(key);
        return json.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>(json.ToString());
    }

    protected Task SetByKeyAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default)
        => _db.StringSetAsync(key, JsonSerializer.Serialize(value), (Expiration)ttl);

    protected Task RemoveByKeyAsync(string key, CancellationToken ct = default)
        => _db.KeyDeleteAsync(key);
}

public abstract class RedisCacheBase<T>(IConnectionMultiplexer redis, string cacheKey)
    : RedisCacheBase(redis), ICache<T>
{
    public Task<T?> GetAsync(CancellationToken ct = default)
        => GetByKeyAsync<T>(cacheKey, ct);

    public Task SetAsync(T value, TimeSpan ttl, CancellationToken ct = default)
        => SetByKeyAsync(cacheKey, value, ttl, ct);

    public Task RemoveAsync(CancellationToken ct = default)
        => RemoveByKeyAsync(cacheKey, ct);
}

public abstract class RedisKeyedCacheBase<TKey, TValue>(IConnectionMultiplexer redis)
    : RedisCacheBase(redis), ICache<TKey, TValue>
{
    protected abstract string BuildKey(TKey key);
    protected abstract TKey ExtractKey(TValue value);

    public Task<TValue?> GetAsync(TKey key, CancellationToken ct = default)
        => GetByKeyAsync<TValue>(BuildKey(key), ct);

    public Task SetAsync(TValue value, TimeSpan ttl, CancellationToken ct = default)
        => SetByKeyAsync(BuildKey(ExtractKey(value)), value, ttl, ct);

    public Task RemoveAsync(TKey key, CancellationToken ct = default)
        => RemoveByKeyAsync(BuildKey(key), ct);
}
