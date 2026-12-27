using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Persistence.Repositories;

public sealed class InvoiceRepository(SeatReservationDbContext dbContext) : IInvoiceRepository
{
    public async Task SaveAsync(Invoice invoice, CancellationToken ct = default)
    {
        dbContext.Invoices.Add(invoice);
        await dbContext.SaveChangesAsync(ct);
    }

    public Task<Invoice?> GetByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
        => dbContext.Invoices
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ReservationId == reservationId, ct);
}
