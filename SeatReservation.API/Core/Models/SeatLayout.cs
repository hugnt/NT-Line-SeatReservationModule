using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models;

public class SeatLayout
{
    public string Id { get; set; } = string.Empty;
    public SeatTier Tier { get; set; }
}
