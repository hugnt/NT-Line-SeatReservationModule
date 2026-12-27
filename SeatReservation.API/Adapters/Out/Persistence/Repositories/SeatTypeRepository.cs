using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Persistence.Repositories;

public sealed class SeatTypeRepository(SeatReservationDbContext dbContext) : ISeatTypeRepository
{
    public Task<List<SeatType>> GetAllAsync(CancellationToken ct = default)
        => dbContext.SeatTypes
            .AsNoTracking()
            .OrderBy(x => x.UnitPrice)
            .ToListAsync(ct);
}
