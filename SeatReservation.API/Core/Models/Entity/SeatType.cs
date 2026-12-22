using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Models.Entity;

public class SeatType
{
    public SeatTier Tier { get; set; }
    public string? DisplayName { get; set; }
    public decimal UnitPrice { get; set; }
}
