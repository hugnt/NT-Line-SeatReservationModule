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
    private readonly Counter<long> _conflictCounter = meter.CreateCounter<long>(TelemetryConstants.Metrics.SeatsConflict);
    private readonly Counter<long> _confirmedCounter = meter.CreateCounter<long>(TelemetryConstants.Metrics.ReservationsConfirmed);

    public async Task<Result<ReservationHold>> HoldSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        using var activity = activitySource.StartActivity(TelemetryConstants.Activities.HoldSeats);
        activity?.SetTag(TelemetryConstants.Tags.GuestId, guestId);
        activity?.SetTag(TelemetryConstants.Tags.SeatsCount, seatIds.Count);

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
        using var activity = activitySource.StartActivity(TelemetryConstants.Activities.Confirm);
        activity?.SetTag(TelemetryConstants.Tags.ReservationId, reservationId);
        activity?.SetTag(TelemetryConstants.Tags.PaymentProvider, paymentProvider.ToString());

        var result = await inner.ConfirmAsync(guestId, reservationId, paymentProvider, contactInfo, ct);
        if (result.IsSuccess)
        {
            _confirmedCounter.Add(1);
            activity?.SetTag(TelemetryConstants.Tags.InvoiceNumber, result.Value!.InvoiceNumber);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        else activity?.SetStatus(ActivityStatusCode.Error, result.Error?.Message);

        return result;
    }

    public async Task<Result> ReleaseAsync(string guestId, Guid reservationId, CancellationToken ct = default)
    {
        using var activity = activitySource.StartActivity(TelemetryConstants.Activities.Release);
        activity?.SetTag(TelemetryConstants.Tags.ReservationId, reservationId);

        var result = await inner.ReleaseAsync(guestId, reservationId, ct);
        activity?.SetStatus(result.IsSuccess ? ActivityStatusCode.Ok : ActivityStatusCode.Error, result.Error?.Message);
        return result;
    }

    public Task<Result<Invoice>> GetInvoiceByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
        => inner.GetInvoiceByReservationIdAsync(reservationId, ct);
}