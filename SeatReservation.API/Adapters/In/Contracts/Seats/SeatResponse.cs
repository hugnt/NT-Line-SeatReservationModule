using SeatReservation.API.Core.Models.Entity;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Seats;

public sealed class SeatItem
{
    public string Id { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public static SeatItem From(Seat s) => new()
    {
        Id = s.Id,
        Tier = s.Tier.ToString(),
        Status = s.Status.ToString()
    };
}

public sealed class SeatResponse
{
    public List<SeatItem> Seats { get; set; } = [];

    [JsonPropertyName("_links")]
    public SeatLinks Links { get; set; } = new();
}
