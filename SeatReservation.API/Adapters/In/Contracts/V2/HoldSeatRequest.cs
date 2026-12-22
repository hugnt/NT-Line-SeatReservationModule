namespace SeatReservation.API.Adapters.In.Contracts.V2;

public sealed class HoldSeatRequest
{
    public List<string> SeatIds { get; set; } = [];
}
