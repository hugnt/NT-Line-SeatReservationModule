namespace SeatReservation.API.Adapters.Out.Decorators;

public static class TelemetryConstants
{
    public const string SourceName = "SeatReservation.Telemetry";

    public static class Activities
    {
        public const string HoldSeats = "Reservation.HoldSeats";
        public const string Confirm = "Reservation.Confirm";
        public const string Release = "Reservation.Release";
    }

    public static class Metrics
    {
        public const string SeatsConflict = "cinema.seats.conflict";
        public const string ReservationsConfirmed = "cinema.reservations.confirmed";
    }

    public static class Tags
    {
        public const string GuestId = "guest_id";
        public const string SeatsCount = "seats.count";
        public const string ReservationId = "reservation.id";
        public const string PaymentProvider = "payment.provider";
        public const string InvoiceNumber = "invoice.number";
    }
}
