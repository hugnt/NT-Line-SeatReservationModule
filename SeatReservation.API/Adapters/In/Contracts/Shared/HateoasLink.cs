namespace SeatReservation.API.Adapters.In.Contracts.Shared;

public class HateoasLink
{
    public string Href { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string? Title { get; set; }
}
