using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models.Entity;

public class Invoice
{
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
}
