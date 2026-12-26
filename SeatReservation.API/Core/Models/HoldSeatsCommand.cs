namespace SeatReservation.API.Core.Models;

public sealed record HoldSeatsCommand(string GuestId, IReadOnlyList<string> SeatIds);
