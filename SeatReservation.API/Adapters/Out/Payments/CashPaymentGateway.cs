using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Payments;

public class CashPaymentGateway : IPaymentGateway
{
    public PaymentProvider Provider => PaymentProvider.Cash;

    public Task<Result<PaymentReceipt>> ChargeAsync(Guid reservationId, decimal amount, CancellationToken ct = default)
    {
        return Task.FromResult(Result.Success(new PaymentReceipt
        {
            Provider = Provider,
            InvoiceNumber = $"INV-CASH-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PaidAt = DateTimeOffset.UtcNow
        }));
    }
}