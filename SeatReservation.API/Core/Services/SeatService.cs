using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Core.Services;

public sealed class SeatService(
    ISeatTypeRepository seatTypeRepository,
    ISeatRepository seatRepository) : ISeatService
{
    public Task<List<SeatType>> GetSeatTypesAsync(CancellationToken ct = default)
        => seatTypeRepository.GetAllAsync(ct);

    public Task<List<Seat>> GetSeatsAsync(CancellationToken ct = default)
        => seatRepository.GetAllSeatsAsync(ct);
}
