using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Core.Services;

public sealed class SeatService(
    ISeatTypeRepository seatTypeRepository,
    ISeatRepository seatRepository) : ISeatService
{
    public async Task<SeatMap> GetSeatMapAsync(CancellationToken ct = default)
    {
        var seatTypes = await seatTypeRepository.GetAllAsync(ct);
        var seats = await seatRepository.GetAllSeatsAsync(ct);

        return new SeatMap
        {
            SeatTypes = seatTypes,
            Seats = seats
        };
    }
}