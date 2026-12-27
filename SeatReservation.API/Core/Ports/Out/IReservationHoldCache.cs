using SeatReservation.API.Core.Models;

namespace SeatReservation.API.Core.Ports.Out;

public interface IReservationHoldCache : ICache<Guid, ReservationHold>;
