using Asp.Versioning;
using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Adapters.In.Contracts.Shared;
using SeatReservation.API.Adapters.In.Endpoints.Reservations;

namespace SeatReservation.API.Adapters.In.Endpoints.Seats;

public static class SeatLinkBuilder
{
    public static SeatLinks ForSeats(ApiVersion version) => new()
    {
        Self = new HateoasLink { Href = SeatRoutes.ForSeats(version), Method = "GET" },
        SeatTypes = new HateoasLink { Href = SeatRoutes.ForSeatTypes(version), Method = "GET", Title = "Danh sách loại ghế" },
        HoldSeats = new HateoasLink { Href = $"/api/{version.ToSegment()}/{ReservationRoutes.Base}", Method = "POST", Title = "Giữ ghế" }
    };

    public static SeatLinks ForSeatTypes(ApiVersion version) => new()
    {
        Self = new HateoasLink { Href = SeatRoutes.ForSeatTypes(version), Method = "GET" },
        Seats = new HateoasLink { Href = SeatRoutes.ForSeats(version), Method = "GET", Title = "Danh sách ghế" }
    };
}
