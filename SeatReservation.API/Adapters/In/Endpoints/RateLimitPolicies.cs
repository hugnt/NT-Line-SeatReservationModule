namespace SeatReservation.API.Adapters.In.Endpoints;

public static class RateLimitPolicies
{
    public const string HoldSeats = "hold-seats";
    public const string AnonymousPartitionKey = "anonymous";

    public static class HoldSeatsLimits
    {
        public const int PermitLimit = 10;
        public const int QueueLimit = 0;
        public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    }
}
