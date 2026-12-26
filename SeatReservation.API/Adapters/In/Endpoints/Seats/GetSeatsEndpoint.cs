using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Seats;

public sealed class GetSeatsEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGroup(SeatRoutes.Base)
            .WithTags(SeatRoutes.Tag)
            .MapGet(string.Empty, Handle);
    }

    private static async Task<IResult> Handle(
        ISeatService seatService, Asp.Versioning.ApiVersion version, CancellationToken ct)
    {
        var seats = await seatService.GetSeatsAsync(ct);
        return Results.Ok(new SeatResponse
        {
            Seats = seats.Select(SeatItem.From).ToList(),
            Links = SeatLinkBuilder.ForSeats(version)
        });
    }
}
