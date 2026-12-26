using System.ComponentModel.DataAnnotations;
using SeatReservation.API.Core.Errors;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class HoldSeatRequestV1
{
    [Required(ErrorMessage = ValidationMessages.SeatIdRequired)]
    [RegularExpression("^[A-Ha-h][1-8]$", ErrorMessage = ValidationMessages.SeatIdV1OutOfRange)]
    public string SeatId { get; set; } = string.Empty;
}
