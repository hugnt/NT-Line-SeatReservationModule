using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisSeatCache(IConnectionMultiplexer redis)
    : RedisCacheBase<List<Seat>>(redis, RedisKeys.SeatsCache), ISeatCache;
