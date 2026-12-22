using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Adapters.In.Contracts.V2;

public sealed class ConfirmReservationRequest
{
    public PaymentProvider PaymentProvider { get; set; } = PaymentProvider.Momo;
    public string? ContactInfo { get; set; }
}