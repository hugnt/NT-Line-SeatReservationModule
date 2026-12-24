using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatRepository
{
    Task<List<SeatLayout>> GetSeatLayoutAsync(CancellationToken ct = default);
    Task<List<Seat>> GetAllSeatsAsync(CancellationToken ct = default);
    Task<bool> TryLockSeatsAsync(string guestId, List<string> seatIds, TimeSpan ttl, CancellationToken ct = default);
    Task ConfirmSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default);
    Task ReleaseLocksAsync(string guestId, List<string> seatIds, CancellationToken ct = default);
}