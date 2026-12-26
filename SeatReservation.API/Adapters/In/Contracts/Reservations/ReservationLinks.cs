using SeatReservation.API.Adapters.In.Contracts.Shared;
using System.Text.Json.Serialization;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public class ReservationLinks
{
    [JsonPropertyName("self")]
    public HateoasLink Self { get; set; } = new();

    [JsonPropertyName("confirm-payment")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? ConfirmPayment { get; set; }

    [JsonPropertyName("release-seat")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? ReleaseSeat { get; set; }

    [JsonPropertyName("download-eticket")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HateoasLink? DownloadETicket { get; set; }
}
