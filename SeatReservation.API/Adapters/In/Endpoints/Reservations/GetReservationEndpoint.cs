using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public sealed class GetReservationEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ReservationRoutes.Base).WithTags(ReservationRoutes.Tag);

        group.MapGet(ReservationRoutes.ById, HandleV1)
            .MapToApiVersion(ApiVersions.V1);

        group.MapGet(ReservationRoutes.ById, HandleV2)
            .MapToApiVersion(ApiVersions.V2);
    }

    private static async Task<IResult> HandleV1(
        Guid id,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.GetDetailAsync(id, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var detail = result.Value!;
        if (detail.Invoice is { } inv)
        {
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

        var hold = detail.Hold!;
        return Results.Ok(new ReservationResponseV1
        {
            ReservationId = hold.Id,
            SeatId = hold.Seats[0].Id,
            TotalPrice = hold.TotalAmount,
            Status = ReservationStatus.Locked,
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(id, ApiVersions.V1)
        });
    }

    private static async Task<IResult> HandleV2(
        Guid id,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.GetDetailAsync(id, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var detail = result.Value!;
        if (detail.Invoice is { } inv)
        {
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

        var hold = detail.Hold!;
        return Results.Ok(new ReservationResponseV2
        {
            ReservationId = hold.Id,
            Seats = hold.Seats,
            TotalAmount = hold.TotalAmount,
            Status = ReservationStatus.Locked,
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(id, ApiVersions.V2)
        });
    }
}
