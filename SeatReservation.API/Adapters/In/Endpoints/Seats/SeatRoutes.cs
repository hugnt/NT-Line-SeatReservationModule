using Asp.Versioning;

namespace SeatReservation.API.Adapters.In.Endpoints.Seats;

public static class SeatRoutes
{
    public const string Base = "seats";
    public const string Tag = "Seats";
    public const string Types = "types";

    public static string ForSeats(ApiVersion version) => $"/api/{version.ToSegment()}/{Base}";
    public static string ForSeatTypes(ApiVersion version) => $"/api/{version.ToSegment()}/{Base}/{Types}";
}
