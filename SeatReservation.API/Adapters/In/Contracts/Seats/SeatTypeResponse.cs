using SeatReservation.API.Core.Models.Entity;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Seats;

public sealed class SeatTypeItem
{
    public string Tier { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public decimal UnitPrice { get; set; }

    public static SeatTypeItem From(SeatType t) => new()
    {
        Tier = t.Tier.ToString(),
        DisplayName = t.DisplayName,
        UnitPrice = t.UnitPrice
    };
}

public sealed class SeatTypeResponse
{
    public List<SeatTypeItem> SeatTypes { get; set; } = [];

    [JsonPropertyName("_links")]
    public SeatLinks Links { get; set; } = new();
}
