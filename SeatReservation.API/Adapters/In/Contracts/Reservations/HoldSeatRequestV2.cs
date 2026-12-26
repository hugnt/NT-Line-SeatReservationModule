using System.ComponentModel.DataAnnotations;
using SeatReservation.API.Core.Errors;

namespace SeatReservation.API.Adapters.In.Contracts.Reservations;

public sealed class HoldSeatRequestV2
{
    [Required(ErrorMessage = ValidationMessages.SeatIdsRequired)]
    [MinLength(1, ErrorMessage = ValidationMessages.SeatIdsRequired)]
    public List<string> SeatIds { get; set; } = [];
}
