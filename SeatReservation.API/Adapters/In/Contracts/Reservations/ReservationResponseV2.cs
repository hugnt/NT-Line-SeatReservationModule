using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Enums;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class ReservationResponseV2
{
    public Guid ReservationId { get; set; }
    public List<ReservationSeatItem> Seats { get; set; } = [];
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; set; }
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public PaymentProvider? PaymentProvider { get; set; }

    [JsonPropertyName("_links")]
    public ReservationLinks Links { get; set; } = new();
}
