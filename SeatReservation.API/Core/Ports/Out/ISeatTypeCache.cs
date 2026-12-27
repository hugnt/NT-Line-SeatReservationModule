using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Core.Ports.Out;

public interface ISeatTypeCache : ICache<List<SeatType>>;
