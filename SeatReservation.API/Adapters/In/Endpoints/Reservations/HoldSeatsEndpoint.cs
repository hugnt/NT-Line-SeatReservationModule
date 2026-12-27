using Microsoft.AspNetCore.Mvc;
using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Adapters.In.Contracts.Shared;
using SeatReservation.API.Adapters.In.Filters;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public sealed class HoldSeatsEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ReservationRoutes.Base).WithTags(ReservationRoutes.Tag);

        group.MapPost("", HandleV1)
            .MapToApiVersion(ApiVersions.V1)
            .RequireRateLimiting(RateLimitPolicies.HoldSeats)
            .AddEndpointFilter<IdempotencyFilter>();

        group.MapPost("", HandleV2)
            .MapToApiVersion(ApiVersions.V2)
            .RequireRateLimiting(RateLimitPolicies.HoldSeats)
            .AddEndpointFilter<IdempotencyFilter>();
    }

    private static async Task<IResult> HandleV1(
        [FromHeader(Name = ApiHeaders.GuestId)] string guestId,
        [FromBody] HoldSeatRequestV1 request,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.HoldSeatsAsync(guestId, [request.SeatId], ct);
        if (!result.IsSuccess) return result.ToProblem();

        var hold = result.Value!;
        var response = new ReservationResponseV1
        {
            ReservationId = hold.Id,
            SeatId = hold.Seats[0].Id,
            TotalPrice = hold.TotalAmount,
            Status = ReservationStatus.Locked,
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(hold.Id, ApiVersions.V1)
        };

        return Results.Created(ReservationRoutes.ForId(hold.Id, ApiVersions.V1), response);
    }

    private static async Task<IResult> HandleV2(
        [FromHeader(Name = ApiHeaders.GuestId)] string guestId,
        [FromBody] HoldSeatRequestV2 request,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.HoldSeatsAsync(guestId, request.SeatIds, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var hold = result.Value!;
        var response = new ReservationResponseV2
        {
            ReservationId = hold.Id,
            Seats = hold.Seats,
            TotalAmount = hold.TotalAmount,
            Status = ReservationStatus.Locked,
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(hold.Id, ApiVersions.V2)
        };

        return Results.Created(ReservationRoutes.ForId(hold.Id, ApiVersions.V2), response);
    }
}
