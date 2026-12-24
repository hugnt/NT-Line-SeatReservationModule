using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;
using System.Text.Json;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisReservationHoldCache(IConnectionMultiplexer redis) : IReservationHoldCache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private static string Key(Guid id) => $"cinema:hold:{id:N}";

    public Task SetAsync(ReservationHold hold, TimeSpan ttl, CancellationToken ct = default)
        => _db.StringSetAsync(Key(hold.Id), JsonSerializer.Serialize(hold), (Expiration)ttl);

    public async Task<ReservationHold?> GetAsync(Guid reservationId, CancellationToken ct = default)
    {
        var json = await _db.StringGetAsync(Key(reservationId));
        return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize<ReservationHold>(json.ToString());
    }

    public Task RemoveAsync(Guid reservationId, CancellationToken ct = default)
        => _db.KeyDeleteAsync(Key(reservationId));
}