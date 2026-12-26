using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models.Entity;

public class Invoice
{
    private const string TicketCodePrefix = "TIX-";

    public Guid Id { get; set; }
    public required string InvoiceNumber { get; set; }
    public Guid ReservationId { get; set; }
    public string? GuestId { get; set; }
    public List<ReservationSeatItem> Seats { get; set; } = [];
    public decimal TotalAmount { get; set; }
    public PaymentProvider PaymentProvider { get; set; }
    public string? ContactInfo { get; set; }
    public string? TicketCode { get; set; }
    public DateTimeOffset PaidAt { get; set; }

    /// <summary>
    /// Domain factory: the only place that knows how a paid hold becomes an invoice + ticket.
    /// </summary>
    public static Invoice Create(ReservationHold hold, PaymentReceipt receipt, string? contactInfo) => new()
    {
        Id = Guid.NewGuid(),
        InvoiceNumber = receipt.InvoiceNumber,
        ReservationId = hold.Id,
        GuestId = hold.GuestId,
        Seats = hold.Seats,
        TotalAmount = hold.TotalAmount,
        PaymentProvider = receipt.Provider,
        ContactInfo = contactInfo,
        TicketCode = GenerateTicketCode(hold.Id),
        PaidAt = receipt.PaidAt
    };

    private static string GenerateTicketCode(Guid reservationId) =>
        $"{TicketCodePrefix}{reservationId.ToString("N")[..8].ToUpperInvariant()}";
}
