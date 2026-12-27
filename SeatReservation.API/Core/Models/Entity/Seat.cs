using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models.Entity;

public class Seat
{
    public required string Id { get; set; }
    public SeatTier Tier { get; set; }
    public SeatStatus Status { get; set; }
    public string? LockedByGuestId { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
}
