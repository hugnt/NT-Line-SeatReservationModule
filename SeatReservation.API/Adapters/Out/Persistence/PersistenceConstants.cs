namespace SeatReservation.API.Adapters.Out.Persistence;

public static class PersistenceConstants
{
    public static class Tables
    {
        public const string SeatTypes = "SeatTypes";
        public const string Seats = "Seats";
        public const string Invoices = "Invoices";
        public const string InvoiceSeats = "InvoiceSeats";
    }

    public static class Columns
    {
        public const string InvoiceId = "InvoiceId";
        public const string SeatId = "SeatId";
    }
}
