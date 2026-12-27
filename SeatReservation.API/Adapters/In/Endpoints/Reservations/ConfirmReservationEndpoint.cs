using Microsoft.AspNetCore.Mvc;
using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Shared;
using SeatReservation.API.Adapters.In.Filters;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public sealed class ConfirmReservationEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("reservations").WithTags("Reservations");

        group.MapPost("{id:guid}/confirm", HandleV1)
            .MapToApiVersion(ApiVersions.V1)
            .AddEndpointFilter<IdempotencyFilter>();

        group.MapPost("{id:guid}/confirm", HandleV2)
            .MapToApiVersion(ApiVersions.V2)
            .AddEndpointFilter<IdempotencyFilter>();
    }

    private static async Task<IResult> HandleV1(
        Guid id,
        [FromHeader(Name = ApiHeaders.GuestId)] string guestId,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.ConfirmAsync(guestId, id, PaymentProvider.Cash, null, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var inv = result.Value!;
        return Results.Ok(new ReservationResponseV1
        {
            ReservationId = inv.ReservationId,
            SeatId = inv.Seats[0].Id,
            TotalPrice = inv.TotalAmount,
            Status = ReservationStatus.Confirmed,
            InvoiceNumber = inv.InvoiceNumber,
            Links = ReservationLinkBuilder.ForInvoice(id, ApiVersions.V1)
        });
    }

    private static async Task<IResult> HandleV2(
        Guid id,
        [FromHeader(Name = ApiHeaders.GuestId)] string guestId,
        [FromBody] ConfirmReservationRequest? request,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.ConfirmAsync(
            guestId, id, request?.PaymentProvider ?? PaymentProvider.Momo, request?.ContactInfo, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var inv = result.Value!;
        return Results.Ok(new ReservationResponseV2
        {
            ReservationId = inv.ReservationId,
            Seats = inv.Seats,
            TotalAmount = inv.TotalAmount,
            Status = ReservationStatus.Confirmed,
            InvoiceId = inv.Id,
            InvoiceNumber = inv.InvoiceNumber,
            PaymentProvider = inv.PaymentProvider,
            Links = ReservationLinkBuilder.ForInvoice(id, ApiVersions.V2)
        });
    }
}
