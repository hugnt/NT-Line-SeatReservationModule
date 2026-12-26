using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Errors;

/// <summary>
/// Single source of truth for every business error the Core can return.
/// Codes are const (stable contract for clients); messages with parameters are factory methods.
/// </summary>
public static class DomainErrors
{
    public static class Codes
    {
        public const string ValidationGeneric = "Validation.Error";

        public const string SeatInvalid = "Seat.Invalid";
        public const string SeatConflict = "Seat.Conflict";

        public const string ReservationNotFound = "Reservation.NotFound";
        public const string ReservationAlreadyConfirmed = "Reservation.AlreadyConfirmed";
        public const string ReservationForbidden = "Reservation.Forbidden";

        public const string InvoiceNotFound = "Invoice.NotFound";

        public const string PaymentUnsupported = "Payment.Unsupported";
    }

    public static class Seat
    {
        public static Error Invalid(string seatId) =>
            Error.Validation(Codes.SeatInvalid, $"Ghế '{seatId}' không tồn tại.");

        public static readonly Error Conflict =
            Error.Conflict(Codes.SeatConflict, "Một hoặc nhiều ghế đã có người giữ hoặc đã bán.");
    }

    public static class Reservation
    {
        public static Error NotFound(Guid reservationId) =>
            Error.NotFound(Codes.ReservationNotFound, $"Không tìm thấy đơn giữ chỗ '{reservationId}' hoặc đã hết hạn.");

        public static readonly Error AlreadyConfirmed =
            Error.Conflict(Codes.ReservationAlreadyConfirmed, "Đơn này đã được thanh toán trước đó.");

        public static readonly Error ForbiddenConfirm =
            Error.Forbidden(Codes.ReservationForbidden, "Bạn không có quyền thanh toán đơn của khách khác.");

        public static readonly Error ForbiddenRelease =
            Error.Forbidden(Codes.ReservationForbidden, "Bạn không có quyền hủy đơn của khách khác.");
    }

    public static class Invoice
    {
        public static readonly Error NotFound =
            Error.NotFound(Codes.InvoiceNotFound, "Chưa có hóa đơn/vé cho đơn này.");
    }

    public static class Payment
    {
        public static Error Unsupported(PaymentProvider provider) =>
            Error.Validation(Codes.PaymentUnsupported, $"Phương thức thanh toán '{provider}' chưa được hỗ trợ.");
    }
}
