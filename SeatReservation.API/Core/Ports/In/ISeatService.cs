using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.In;

public interface ISeatService
{
    Task<List<SeatType>> GetSeatTypesAsync(CancellationToken ct = default);
    Task<List<Seat>> GetSeatsAsync(CancellationToken ct = default);
}
