using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisReservationHoldCache(IConnectionMultiplexer redis)
    : RedisKeyedCacheBase<Guid, ReservationHold>(redis), IReservationHoldCache
{
    protected override string BuildKey(Guid key) => RedisKeys.ReservationHold(key);
    protected override Guid ExtractKey(ReservationHold value) => value.Id;
}
