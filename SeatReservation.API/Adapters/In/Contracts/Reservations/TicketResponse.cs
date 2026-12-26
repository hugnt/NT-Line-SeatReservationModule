using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class TicketResponse
{
    public string TicketCode { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid ReservationId { get; set; }
    public List<ReservationSeatItem> Seats { get; set; } = [];
    public decimal TotalAmount { get; set; }
    public PaymentProvider PaymentProvider { get; set; }
    public string? ContactInfo { get; set; }
    public DateTimeOffset PaidAt { get; set; }
}
