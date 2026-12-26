using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Seats;

public sealed class GetSeatTypesEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(SeatRoutes.Base)
            .WithTags(SeatRoutes.Tag)
            .MapGet(SeatRoutes.Types, Handle);

    }

    private static async Task<IResult> Handle(
        ISeatService seatService, Asp.Versioning.ApiVersion version, CancellationToken ct)
    {
        var seatTypes = await seatService.GetSeatTypesAsync(ct);
        return Results.Ok(new SeatTypeResponse
        {
            SeatTypes = seatTypes.Select(SeatTypeItem.From).ToList(),
            Links = SeatLinkBuilder.ForSeatTypes(version)
        });
    }
}
