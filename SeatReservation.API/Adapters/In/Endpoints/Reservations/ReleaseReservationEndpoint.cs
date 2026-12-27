using Microsoft.AspNetCore.Mvc;
using SeatReservation.API.Adapters.In.Contracts.Shared;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public sealed class ReleaseReservationEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        // Không gọi MapToApiVersion -> tự động chạy cho TẤT CẢ version trong ApiVersionSet (v1, v2, ...)
        app.MapGroup(ReservationRoutes.Base)
            .WithTags(ReservationRoutes.Tag)
            .MapDelete(ReservationRoutes.ById, Handle);
    }

    private static async Task<IResult> Handle(
        Guid id,
        [FromHeader(Name = ApiHeaders.GuestId)] string guestId,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.ReleaseAsync(guestId, id, ct);
        return !result.IsSuccess ? result.ToProblem() : Results.NoContent();
    }
}
