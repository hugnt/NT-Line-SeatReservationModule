using SeatReservation.API.Adapters.In.Contracts.Seats;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Seats;

public sealed class GetSeatsEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(SeatRoutes.Base).WithTags(SeatRoutes.Tag);

        group.MapGet("", HandleV1).MapToApiVersion(ApiVersions.V1);
        group.MapGet("", HandleV2).MapToApiVersion(ApiVersions.V2);
    }

    private static Task<IResult> HandleV1(ISeatService seatService, CancellationToken ct)
        => Handle(seatService, ApiVersions.V1, ct);

    private static Task<IResult> HandleV2(ISeatService seatService, CancellationToken ct)
        => Handle(seatService, ApiVersions.V2, ct);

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
