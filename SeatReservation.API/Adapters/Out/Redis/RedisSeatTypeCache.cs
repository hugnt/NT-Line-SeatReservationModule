using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisSeatTypeCache(IConnectionMultiplexer redis)
    : RedisCacheBase<List<SeatType>>(redis, RedisKeys.SeatTypesCache), ISeatTypeCache;
