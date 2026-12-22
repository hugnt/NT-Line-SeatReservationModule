namespace SeatReservation.API.Adapters.In.Contracts.Common;

public static class ReservationLinkBuilder
{
    public static ReservationLinks ForHold(Guid reservationId, string version)
    {
        var baseUrl = $"/api/{version}/reservations/{reservationId}";
        return new ReservationLinks
        {
            Self = new HateoasLink { Href = baseUrl, Method = "GET" },
            ConfirmPayment = new HateoasLink { Href = $"{baseUrl}/confirm", Method = "POST", Title = "Xác nhận thanh toán" },
            ReleaseSeat = new HateoasLink { Href = baseUrl, Method = "DELETE", Title = "Hủy giữ ghế" }
        };
    }

    public static ReservationLinks ForInvoice(Guid reservationId, string version)
    {
        var baseUrl = $"/api/{version}/reservations/{reservationId}";
        return new ReservationLinks
        {
            Self = new HateoasLink { Href = baseUrl, Method = "GET" },
            DownloadETicket = new HateoasLink { Href = $"{baseUrl}/ticket", Method = "GET", Title = "Tải vé điện tử" }
        };
    }
}