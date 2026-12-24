using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Ports.Out;

public interface IPaymentGateway
{
    PaymentProvider Provider { get; }
    Task<Result<PaymentReceipt>> ChargeAsync(Guid reservationId, decimal amount, CancellationToken ct = default);
}
