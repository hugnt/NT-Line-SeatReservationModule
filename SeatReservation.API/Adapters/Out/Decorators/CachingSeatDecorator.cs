using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Decorators;

public sealed class CachingSeatDecorator(ISeatService inner, ISeatCache cache) : ISeatService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(10);

    public async Task<SeatMap> GetSeatMapAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetAsync(ct);
        if (cached is not null) return cached;

        var fresh = await inner.GetSeatMapAsync(ct);
        await cache.SetAsync(fresh, CacheTtl, ct);
        return fresh;
    }
}