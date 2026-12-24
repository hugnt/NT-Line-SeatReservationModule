using SeatReservation.API.Core.Models;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatCache
{
    Task<SeatMap?> GetAsync(CancellationToken ct = default);
    Task SetAsync(SeatMap seatMap, TimeSpan ttl, CancellationToken ct = default);
    Task InvalidateAsync(CancellationToken ct = default);
}