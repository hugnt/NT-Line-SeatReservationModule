namespace SeatReservation.API.Adapters.Out.Redis;

public static class RedisKeys
{
    public const string SeatsCache = "cinema:seats:cache";
    public const string SeatTypesCache = "cinema:seat-types:cache";
    public const string ReservationHoldPrefix = "cinema:hold:";

    public static string ReservationHold(Guid reservationId) => $"{ReservationHoldPrefix}{reservationId:N}";
}
