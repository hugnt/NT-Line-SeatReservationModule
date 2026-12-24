using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface IInvoiceRepository
{
    Task SaveAsync(Invoice invoice, CancellationToken ct = default);
    Task<Invoice?> GetByReservationIdAsync(Guid reservationId, CancellationToken ct = default);
}
