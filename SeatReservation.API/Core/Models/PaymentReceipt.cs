using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models;

public class PaymentReceipt
{
    public PaymentProvider Provider { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTimeOffset PaidAt { get; set; }
}