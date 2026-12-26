using Asp.Versioning;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public static class ReservationRoutes
{
    public const string Base = "reservations";
    public const string Tag = "Reservations";

    public const string ById = "{id:guid}";
    public const string Confirm = "{id:guid}/confirm";
    public const string Ticket = "{id:guid}/ticket";

    public static string ForId(Guid id, ApiVersion version) => $"/api/{version.ToSegment()}/{Base}/{id}";
}
