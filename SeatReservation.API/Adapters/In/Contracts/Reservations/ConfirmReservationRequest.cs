using System.ComponentModel.DataAnnotations;
using SeatReservation.API.Core.Errors;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class ConfirmReservationRequest
{
    [EnumDataType(typeof(PaymentProvider), ErrorMessage = ValidationMessages.PaymentProviderInvalid)]
    public PaymentProvider PaymentProvider { get; set; } = PaymentProvider.Momo;

    [MaxLength(200, ErrorMessage = ValidationMessages.ContactInfoTooLong)]
    public string? ContactInfo { get; set; }
}
