using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Payments;

public class MomoPaymentGateway : IPaymentGateway
{
    public PaymentProvider Provider => PaymentProvider.Momo;

    public async Task<Result<PaymentReceipt>> ChargeAsync(Guid reservationId, decimal amount, CancellationToken ct = default)
    {
        await Task.Delay(80, ct);
        return Result.Success(new PaymentReceipt
        {
            Provider = Provider,
            InvoiceNumber = $"INV-MOMO-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PaidAt = DateTimeOffset.UtcNow
        });
    }
}