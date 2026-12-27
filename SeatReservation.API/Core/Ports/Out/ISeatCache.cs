using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatCache : ICache<List<Seat>>;
