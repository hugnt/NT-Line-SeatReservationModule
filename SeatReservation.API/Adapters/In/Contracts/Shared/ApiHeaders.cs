namespace SeatReservation.API.Adapters.In.Contracts.Shared;

public static class ApiHeaders
{
    public const string GuestId = "X-Guest-Id";
    public const string IdempotencyKey = "Idempotency-Key";
    public const string IdempotencyReplay = "X-Idempotency-Replay";
}
