using FluentValidation;
using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Errors;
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
    IPaymentGatewayFactory paymentGatewayFactory,
    IValidator<HoldSeatsCommand> holdSeatsValidator) : IReservationService
{
    private static readonly TimeSpan HoldTtl = TimeSpan.FromMinutes(5);

    public async Task<Result<ReservationHold>> HoldSeatsAsync(
        string guestId,
        List<string> seatIds,
        CancellationToken ct = default)
    {
        var validation = await holdSeatsValidator.ValidateAsync(new HoldSeatsCommand(guestId, seatIds), ct);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .Select(e => Error.Validation(e.ErrorCode ?? DomainErrors.Codes.ValidationGeneric, e.ErrorMessage))
                .ToList();
            return Result.Failure<ReservationHold>(errors);
        }

        var normalized = seatIds.Select(s => s.Trim().ToUpperInvariant()).Distinct().ToList();
        var layouts = await seatRepository.GetSeatLayoutAsync(ct);
        var seatTypes = await seatTypeRepository.GetAllAsync(ct);

        var items = new List<ReservationSeatItem>(normalized.Count);
        foreach (var seatId in normalized)
        {
            var layout = layouts.FirstOrDefault(x => string.Equals(x.Id, seatId, StringComparison.OrdinalIgnoreCase));
            var seatType = layout is null ? null : seatTypes.FirstOrDefault(x => x.Tier == layout.Tier);

            if (layout is null || seatType is null)
                return Result.Failure<ReservationHold>(DomainErrors.Seat.Invalid(seatId));

            items.Add(new ReservationSeatItem
            {
                Id = layout.Id,
                Tier = layout.Tier,
                UnitPrice = seatType.UnitPrice
            });
        }

        var locked = await seatRepository.TryLockSeatsAsync(guestId, normalized, HoldTtl, ct);
        if (!locked)
            return Result.Failure<ReservationHold>(DomainErrors.Seat.Conflict);

        var hold = ReservationHold.Create(guestId, items, HoldTtl);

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

        return Result.Failure<ReservationDetail>(DomainErrors.Reservation.NotFound(reservationId));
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
            return Result.Failure<Invoice>(DomainErrors.Reservation.AlreadyConfirmed);

        var hold = await holdCache.GetAsync(reservationId, ct);
        if (hold is null)
            return Result.Failure<Invoice>(DomainErrors.Reservation.NotFound(reservationId));

        if (!hold.IsOwnedBy(guestId))
            return Result.Failure<Invoice>(DomainErrors.Reservation.ForbiddenConfirm);

        var gatewayResult = paymentGatewayFactory.GetGateway(paymentProvider);
        if (!gatewayResult.IsSuccess)
            return Result.Failure<Invoice>(gatewayResult.Errors);

        var chargeResult = await gatewayResult.Value!.ChargeAsync(hold.Id, hold.TotalAmount, ct);
        if (!chargeResult.IsSuccess)
            return Result.Failure<Invoice>(chargeResult.Errors);

        var receipt = chargeResult.Value!;
        var seatIds = hold.Seats.Select(s => s.Id).ToList();
        await seatRepository.ConfirmSeatsAsync(guestId, seatIds, ct);

        var invoice = Invoice.Create(hold, receipt, contactInfo);

        await invoiceRepository.SaveAsync(invoice, ct);
        await holdCache.RemoveAsync(hold.Id, ct);
        await seatCache.InvalidateAsync(ct);

        return Result.Success(invoice);
    }

    public async Task<Result> ReleaseAsync(string guestId, Guid reservationId, CancellationToken ct = default)
    {
        var hold = await holdCache.GetAsync(reservationId, ct);
        if (hold is null)
            return Result.Failure(DomainErrors.Reservation.NotFound(reservationId));

        if (!hold.IsOwnedBy(guestId))
            return Result.Failure(DomainErrors.Reservation.ForbiddenRelease);

        await seatRepository.ReleaseLocksAsync(guestId, hold.Seats.Select(s => s.Id).ToList(), ct);
        await holdCache.RemoveAsync(hold.Id, ct);
        await seatCache.InvalidateAsync(ct);

        return Result.Success();
    }

    public async Task<Result<Invoice>> GetInvoiceByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
    {
        var invoice = await invoiceRepository.GetByReservationIdAsync(reservationId, ct);
        return invoice is null
            ? Result.Failure<Invoice>(DomainErrors.Invoice.NotFound)
            : Result.Success(invoice);
    }
}