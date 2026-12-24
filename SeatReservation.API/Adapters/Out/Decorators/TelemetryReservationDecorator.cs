using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SeatReservation.API.Adapters.Out.Decorators;

public sealed class TelemetryReservationDecorator(
    IReservationService inner,
    ActivitySource activitySource,
    Meter meter) : IReservationService
{
    private readonly Counter<long> _conflictCounter = meter.CreateCounter<long>("cinema.seats.conflict");
    private readonly Counter<long> _confirmedCounter = meter.CreateCounter<long>("cinema.reservations.confirmed");

    public async Task<Result<ReservationHold>> HoldSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        using var activity = activitySource.StartActivity("Reservation.HoldSeats");
        activity?.SetTag("guest_id", guestId);
        activity?.SetTag("seats.count", seatIds.Count);

        var result = await inner.HoldSeatsAsync(guestId, seatIds, ct);
        if (!result.IsSuccess)
        {
            if (result.Error?.Type == ErrorType.Conflict) _conflictCounter.Add(1);
            activity?.SetStatus(ActivityStatusCode.Error, result.Error?.Message);
        }
        else activity?.SetStatus(ActivityStatusCode.Ok);

        return result;
    }

    public Task<Result<ReservationDetail>> GetDetailAsync(Guid reservationId, CancellationToken ct = default)
        => inner.GetDetailAsync(reservationId, ct);

    public async Task<Result<Invoice>> ConfirmAsync(string guestId, Guid reservationId, PaymentProvider paymentProvider, string? contactInfo, CancellationToken ct = default)
    {
        using var activity = activitySource.StartActivity("Reservation.Confirm");
        activity?.SetTag("reservation.id", reservationId);
        activity?.SetTag("payment.provider", paymentProvider.ToString());

        var result = await inner.ConfirmAsync(guestId, reservationId, paymentProvider, contactInfo, ct);
        if (result.IsSuccess)
        {
            _confirmedCounter.Add(1);
            activity?.SetTag("invoice.number", result.Value!.InvoiceNumber);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        else activity?.SetStatus(ActivityStatusCode.Error, result.Error?.Message);

        return result;
    }

    public async Task<Result> ReleaseAsync(string guestId, Guid reservationId, CancellationToken ct = default)
    {
        using var activity = activitySource.StartActivity("Reservation.Release");
        activity?.SetTag("reservation.id", reservationId);

        var result = await inner.ReleaseAsync(guestId, reservationId, ct);
        activity?.SetStatus(result.IsSuccess ? ActivityStatusCode.Ok : ActivityStatusCode.Error, result.Error?.Message);
        return result;
    }

    public Task<Result<Invoice>> GetInvoiceByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
        => inner.GetInvoiceByReservationIdAsync(reservationId, ct);
}