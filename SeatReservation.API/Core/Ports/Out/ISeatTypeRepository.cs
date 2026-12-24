using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatTypeRepository
{
    Task<List<SeatType>> GetAllAsync(CancellationToken ct = default);
}
