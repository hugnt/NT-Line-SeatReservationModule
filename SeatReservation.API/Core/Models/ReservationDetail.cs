using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Models;

public sealed class ReservationDetail
{
    public ReservationHold? Hold { get; set; }
    public Invoice? Invoice { get; set; }
}