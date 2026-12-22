using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models;

public class ReservationSeatItem
{
    public required string Id { get; set; }
    public SeatTier Tier { get; set; }
    public decimal UnitPrice { get; set; }
}

public class ReservationHold
{
    public Guid Id { get; set; }
    public required string GuestId { get; set; }
    public required List<ReservationSeatItem> Seats { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

