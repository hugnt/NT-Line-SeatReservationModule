using SeatReservation.API.Adapters.Out.Data;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisSeatRepository(
    IConnectionMultiplexer redis,
    CinemaDataLoader dataLoader) : ISeatRepository
{
    private readonly IDatabase _db = redis.GetDatabase();

    private const string AtomicLockLua = """
        for i = 1, #KEYS do
            if redis.call('EXISTS', KEYS[i]) == 1 then
                return 0
            end
        end
        for i = 1, #KEYS do
            redis.call('SET', KEYS[i], ARGV[1], 'PX', ARGV[2])
        end
        return 1
        """;

    private static string SeatKey(string seatId) => $"cinema:seat:{seatId}";

    public Task<List<SeatLayout>> GetSeatLayoutAsync(CancellationToken ct = default)
        => Task.FromResult(dataLoader.Seats);

    public async Task<List<Seat>> GetAllSeatsAsync(CancellationToken ct = default)
    {
        var layouts = dataLoader.Seats;
        var keys = layouts.Select(s => (RedisKey)SeatKey(s.Id)).ToArray();
        var values = await _db.StringGetAsync(keys);

        var seats = new List<Seat>(layouts.Count);
        for (var i = 0; i < layouts.Count; i++)
        {
            var layout = layouts[i];
            var raw = values[i].ToString();

            var (status, owner) = raw switch
            {
                var s when s.StartsWith("CONFIRMED:") => (SeatStatus.Confirmed, s["CONFIRMED:".Length..]),
                var s when s.StartsWith("LOCKED:") => (SeatStatus.Locked, s["LOCKED:".Length..]),
                _ => (SeatStatus.Available, (string?)null)
            };

            seats.Add(new Seat
            {
                Id = layout.Id,
                Tier = layout.Tier,
                Status = status,
                LockedByGuestId = owner
            });
        }

        return seats;
    }

    public async Task<bool> TryLockSeatsAsync(string guestId, List<string> seatIds, TimeSpan ttl, CancellationToken ct = default)
    {
        var keys = seatIds.Select(id => (RedisKey)SeatKey(id)).ToArray();
        var result = (int)await _db.ScriptEvaluateAsync(
            AtomicLockLua, keys, [$"LOCKED:{guestId}", (long)ttl.TotalMilliseconds]);

        return result == 1;
    }

    public async Task ConfirmSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        var batch = _db.CreateBatch();
        var expiry = (Expiration)TimeSpan.FromHours(24);
        var tasks = seatIds
            .Select(id => batch.StringSetAsync(SeatKey(id), $"CONFIRMED:{guestId}", expiry))
            .ToArray();

        batch.Execute();
        await Task.WhenAll(tasks);
    }

    public async Task ReleaseLocksAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        foreach (var id in seatIds)
        {
            var key = SeatKey(id);
            if (await _db.StringGetAsync(key) == $"LOCKED:{guestId}")
                await _db.KeyDeleteAsync(key);
        }
    }
}