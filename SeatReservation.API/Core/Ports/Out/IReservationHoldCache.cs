using SeatReservation.API.Core.Models;

namespace SeatReservation.API.Core.Ports.Out;

public interface IReservationHoldCache
{
    Task SetAsync(ReservationHold hold, TimeSpan ttl, CancellationToken ct = default);
    Task<ReservationHold?> GetAsync(Guid reservationId, CancellationToken ct = default);
    Task RemoveAsync(Guid reservationId, CancellationToken ct = default);
}
