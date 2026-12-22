using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Models;

public class SeatMap
{
    public List<SeatType> SeatTypes { get; set; } = [];
    public List<Seat> Seats { get; set; } = [];
}