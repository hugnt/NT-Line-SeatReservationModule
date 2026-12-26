using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class ReservationResponseV1
{
    public Guid ReservationId { get; set; }
    public string SeatId { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? InvoiceNumber { get; set; }

    [JsonPropertyName("_links")]
    public ReservationLinks Links { get; set; } = new();
}
