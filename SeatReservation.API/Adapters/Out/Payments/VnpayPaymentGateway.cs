using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Payments;

public class VnpayPaymentGateway : IPaymentGateway
{
    public PaymentProvider Provider => PaymentProvider.Vnpay;

    public async Task<Result<PaymentReceipt>> ChargeAsync(Guid reservationId, decimal amount, CancellationToken ct = default)
    {
        await Task.Delay(120, ct);
        return Result.Success(new PaymentReceipt
        {
            Provider = Provider,
            InvoiceNumber = $"INV-VNP-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            PaidAt = DateTimeOffset.UtcNow
        });
    }
}