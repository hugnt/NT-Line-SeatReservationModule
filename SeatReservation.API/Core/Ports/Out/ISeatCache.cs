using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatCache
{
    Task<List<SeatType>?> GetSeatTypesAsync(CancellationToken ct = default);
    Task SetSeatTypesAsync(List<SeatType> seatTypes, TimeSpan ttl, CancellationToken ct = default);

    Task<List<Seat>?> GetSeatsAsync(CancellationToken ct = default);
    Task SetSeatsAsync(List<Seat> seats, TimeSpan ttl, CancellationToken ct = default);

    /// <summary>Invalidates the seat availability cache (seat types are static and left untouched).</summary>
    Task InvalidateAsync(CancellationToken ct = default);
}
