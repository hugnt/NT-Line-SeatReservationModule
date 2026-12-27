using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Seats;

public sealed class SeatItem
{
    public string Id { get; set; } = string.Empty;
    public string Tier { get; set; } = string.Empty;
    public SeatStatus Status { get; set; }

    public static SeatItem From(Seat s) => new()
    {
        Id = s.Id,
        Tier = s.Tier.ToString(),
        Status = s.Status
    };
}

public sealed class SeatResponse
{
    public List<SeatItem> Seats { get; set; } = [];

    [JsonPropertyName("_links")]
    public SeatLinks Links { get; set; } = new();
}
