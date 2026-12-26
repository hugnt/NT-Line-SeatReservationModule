namespace SeatReservation.API.Core.Errors;

/// <summary>
/// Input validation messages. Must be <c>const</c> so they can be used inside attributes
/// (DataAnnotations on request contracts) as well as FluentValidation rules in Core.
/// </summary>
public static class ValidationMessages
{
    public const string GuestIdRequired = "Thiếu thông tin khách hàng (GuestId).";

    public const string SeatIdRequired = "Phải nhập mã ghế.";
    public const string SeatIdEmpty = "Mã ghế không được để trống.";
    public const string SeatIdsRequired = "Phải chọn ít nhất 1 ghế.";
    public const string SeatIdOutOfRange = "Mã ghế '{PropertyValue}' phải nằm trong khoảng A1–I8.";
    public const string SeatIdV1OutOfRange = "API v1 chỉ hỗ trợ ghế đơn hàng A–H (A1–H8). Dùng v2 để đặt ghế đôi hàng I.";
    public const string MaxSeatsPerBooking = "Tối đa 8 ghế mỗi lần đặt.";
    public const string SweetboxMustBePaired = "Ghế đôi hàng I (Sweetbox) phải chọn theo cặp (I1-I2, I3-I4, I5-I6, I7-I8).";

    public const string PaymentProviderInvalid = "Phương thức thanh toán không hợp lệ.";
    public const string ContactInfoTooLong = "Thông tin liên hệ tối đa 200 ký tự.";
}
