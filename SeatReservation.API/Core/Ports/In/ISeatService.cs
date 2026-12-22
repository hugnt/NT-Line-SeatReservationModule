using SeatReservation.API.Core.Models;

namespace SeatReservation.API.Core.Ports.In;

public interface ISeatService
{
    Task<SeatMap> GetSeatMapAsync(CancellationToken ct = default);
}