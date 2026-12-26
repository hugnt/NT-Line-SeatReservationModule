using SeatReservation.API.Adapters.In.Contracts.Shared;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Seats;

public class SeatLinks
{
    [JsonPropertyName("self")]
    public HateoasLink Self { get; set; } = new();

    [JsonPropertyName("seat-types")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? SeatTypes { get; set; }

    [JsonPropertyName("seats")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? Seats { get; set; }

    [JsonPropertyName("hold-seats")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? HoldSeats { get; set; }
}
