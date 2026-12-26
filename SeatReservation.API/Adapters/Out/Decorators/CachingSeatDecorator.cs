using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Decorators;

public sealed class CachingSeatDecorator(ISeatService inner, ISeatCache cache) : ISeatService
{
    private static readonly TimeSpan SeatsTtl = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SeatTypesTtl = TimeSpan.FromMinutes(10);

    public async Task<List<SeatType>> GetSeatTypesAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetSeatTypesAsync(ct);
        if (cached is not null) return cached;

        var fresh = await inner.GetSeatTypesAsync(ct);
        await cache.SetSeatTypesAsync(fresh, SeatTypesTtl, ct);
        return fresh;
    }

    public async Task<List<Seat>> GetSeatsAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetSeatsAsync(ct);
        if (cached is not null) return cached;

        var fresh = await inner.GetSeatsAsync(ct);
        await cache.SetSeatsAsync(fresh, SeatsTtl, ct);
        return fresh;
    }
}
