using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Ports.In;

public interface IReservationService
{
    Task<Result<ReservationHold>> HoldSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default);
    Task<Result<ReservationDetail>> GetDetailAsync(Guid reservationId, CancellationToken ct = default);
    Task<Result<Invoice>> ConfirmAsync(string guestId, Guid reservationId, PaymentProvider paymentProvider, string? contactInfo, CancellationToken ct = default);
    Task<Result> ReleaseAsync(string guestId, Guid reservationId, CancellationToken ct = default);
    Task<Result<Invoice>> GetInvoiceByReservationIdAsync(Guid reservationId, CancellationToken ct = default);
}