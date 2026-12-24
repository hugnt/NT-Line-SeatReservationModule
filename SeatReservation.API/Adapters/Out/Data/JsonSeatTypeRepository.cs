using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Data;

public sealed class JsonSeatTypeRepository(CinemaDataLoader dataLoader) : ISeatTypeRepository
{
    public Task<List<SeatType>> GetAllAsync(CancellationToken ct = default)
        => Task.FromResult(dataLoader.SeatTypes);
}
