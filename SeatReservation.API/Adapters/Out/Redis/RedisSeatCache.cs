using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;
using System.Text.Json;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisSeatCache(IConnectionMultiplexer redis) : ISeatCache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private const string SeatsKey = "cinema:seats:cache";
    private const string SeatTypesKey = "cinema:seat-types:cache";

    public Task<List<SeatType>?> GetSeatTypesAsync(CancellationToken ct = default)
        => GetAsync<SeatType>(SeatTypesKey);

    public Task SetSeatTypesAsync(List<SeatType> seatTypes, TimeSpan ttl, CancellationToken ct = default)
        => SetAsync(SeatTypesKey, seatTypes, ttl);

    public Task<List<Seat>?> GetSeatsAsync(CancellationToken ct = default)
        => GetAsync<Seat>(SeatsKey);

    public Task SetSeatsAsync(List<Seat> seats, TimeSpan ttl, CancellationToken ct = default)
        => SetAsync(SeatsKey, seats, ttl);

    public Task InvalidateAsync(CancellationToken ct = default)
        => _db.KeyDeleteAsync(SeatsKey);

    private async Task<List<T>?> GetAsync<T>(string key)
    {
        var json = await _db.StringGetAsync(key);
        return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize<List<T>>(json.ToString());
    }

    private Task SetAsync<T>(string key, List<T> value, TimeSpan ttl)
        => _db.StringSetAsync(key, JsonSerializer.Serialize(value), (Expiration)ttl);
}
