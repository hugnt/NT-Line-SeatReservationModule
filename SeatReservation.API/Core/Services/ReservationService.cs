using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Core.Services;

public sealed class ReservationService(
    ISeatTypeRepository seatTypeRepository,
    ISeatRepository seatRepository,
    ISeatCache seatCache,
    IReservationHoldCache holdCache,
    IInvoiceRepository invoiceRepository,
    IPaymentGatewayFactory paymentGatewayFactory) : IReservationService
{
    private static readonly TimeSpan HoldTtl = TimeSpan.FromMinutes(5);

    public async Task<Result<ReservationHold>> HoldSeatsAsync(
        string guestId,
        List<string> seatIds,
        CancellationToken ct = default)
    {
        var normalized = seatIds.Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();
        var layouts = await seatRepository.GetSeatLayoutAsync(ct);
        var seatTypes = await seatTypeRepository.GetAllAsync(ct);

        var items = new List<ReservationSeatItem>(normalized.Count);
        foreach (var seatId in normalized)
        {
            var layout = layouts.FirstOrDefault(x => string.Equals(x.Id, seatId, StringComparison.OrdinalIgnoreCase));
            var seatType = layout is null ? null : seatTypes.FirstOrDefault(x => x.Tier == layout.Tier);

            if (layout is null || seatType is null)
                return Result.Failure<ReservationHold>(Error.Validation("Seat.Invalid", $"Ghế '{seatId}' không tồn tại."));

            items.Add(new ReservationSeatItem
            {
                Id = layout.Id,
                Tier = layout.Tier,
                UnitPrice = seatType.UnitPrice
            });
        }

        var locked = await seatRepository.TryLockSeatsAsync(guestId, normalized, HoldTtl, ct);
        if (!locked)
            return Result.Failure<ReservationHold>(Error.Conflict("Seat.Conflict", "Một hoặc nhiều ghế đã có người giữ hoặc đã bán."));

        var now = DateTimeOffset.UtcNow;
        var hold = new ReservationHold
        {
            Id = Guid.NewGuid(),
            GuestId = guestId,
            Seats = items,
            TotalAmount = items.Sum(x => x.UnitPrice),
            CreatedAt = now,
            ExpiresAt = now.Add(HoldTtl)
        };

        await holdCache.SetAsync(hold, HoldTtl, ct);
        await seatCache.InvalidateAsync(ct);

        return Result.Success(hold);
    }

    public async Task<Result<ReservationDetail>> GetDetailAsync(Guid reservationId, CancellationToken ct = default)
    {
        var invoice = await invoiceRepository.GetByReservationIdAsync(reservationId, ct);
        if (invoice is not null)
            return Result.Success(new ReservationDetail { Invoice = invoice });

        var hold = await holdCache.GetAsync(reservationId, ct);
        if (hold is not null)
            return Result.Success(new ReservationDetail { Hold = hold });

        return Result.Failure<ReservationDetail>(Error.NotFound("Reservation.NotFound", $"Không tìm thấy đơn giữ chỗ '{reservationId}' hoặc đã hết hạn."));
    }

    public async Task<Result<Invoice>> ConfirmAsync(
        string guestId,
        Guid reservationId,
        PaymentProvider paymentProvider,
        string? contactInfo,
        CancellationToken ct = default)
    {
        var existingInvoice = await invoiceRepository.GetByReservationIdAsync(reservationId, ct);
        if (existingInvoice is not null)
            return Result.Failure<Invoice>(Error.Conflict("Reservation.AlreadyConfirmed", "Đơn này đã được thanh toán trước đó."));

        var hold = await holdCache.GetAsync(reservationId, ct);
        if (hold is null)
            return Result.Failure<Invoice>(Error.NotFound("Reservation.NotFound", $"Phiên giữ chỗ '{reservationId}' không tồn tại hoặc đã hết hạn 5 phút."));

        if (!string.Equals(hold.GuestId, guestId, StringComparison.Ordinal))
            return Result.Failure<Invoice>(Error.Forbidden("Reservation.Forbidden", "Bạn không có quyền thanh toán đơn của khách khác."));

        var gatewayResult = paymentGatewayFactory.GetGateway(paymentProvider);
        if (!gatewayResult.IsSuccess)
            return Result.Failure<Invoice>(gatewayResult.Errors!);

        var chargeResult = await gatewayResult.Value.ChargeAsync(hold.Id, hold.TotalAmount, ct);
        if (!chargeResult.IsSuccess)
            return Result.Failure<Invoice>(chargeResult.Errors!);

        var receipt = chargeResult.Value;
        var seatIds = hold.Seats.Select(s => s.Id).ToList();
        await seatRepository.ConfirmSeatsAsync(guestId, seatIds, ct);

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = receipt.InvoiceNumber,
            ReservationId = hold.Id,
            GuestId = guestId,
            Seats = hold.Seats,
            TotalAmount = hold.TotalAmount,
            Currency = "VND",
            PaymentProvider = receipt.Provider,
            ContactInfo = contactInfo,
            TicketCode = $"TIX-{hold.Id.ToString("N")[..8].ToUpperInvariant()}",
            PaidAt = receipt.PaidAt
        };

        await invoiceRepository.SaveAsync(invoice, ct);
        await holdCache.RemoveAsync(hold.Id, ct);
        await seatCache.InvalidateAsync(ct);

        return Result.Success(invoice);
    }

    public async Task<Result> ReleaseAsync(string guestId, Guid reservationId, CancellationToken ct = default)
    {
        var hold = await holdCache.GetAsync(reservationId, ct);
        if (hold is null)
            return Result.Failure(Error.NotFound("Reservation.NotFound", $"Không tìm thấy phiên giữ chỗ '{reservationId}'."));

        if (!string.Equals(hold.GuestId, guestId, StringComparison.Ordinal))
            return Result.Failure(Error.Forbidden("Reservation.Forbidden", "Bạn không có quyền hủy đơn của khách khác."));

        await seatRepository.ReleaseLocksAsync(guestId, hold.Seats.Select(s => s.Id).ToList(), ct);
        await holdCache.RemoveAsync(hold.Id, ct);
        await seatCache.InvalidateAsync(ct);

        return Result.Success();
    }

    public async Task<Result<Invoice>> GetInvoiceByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
    {
        var invoice = await invoiceRepository.GetByReservationIdAsync(reservationId, ct);
        return invoice is null
            ? Result.Failure<Invoice>(Error.NotFound("Invoice.NotFound", "Chưa có hóa đơn/vé cho đơn này."))
            : Result.Success(invoice);
    }
}