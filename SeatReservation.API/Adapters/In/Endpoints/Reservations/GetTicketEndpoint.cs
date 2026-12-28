using SeatReservation.API.Adapters.In.Contracts.Reservations;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Endpoints.Reservations;

public sealed class GetTicketEndpoint : IEndpoint
{
    public void Map(IEndpointRouteBuilder app)
    {
        // Hỗ trợ cả v1 và v2 (khớp với ReservationLinkBuilder.ForInvoice)
        app.MapGroup(ReservationRoutes.Base)
            .WithTags(ReservationRoutes.Tag)
            .MapGet(ReservationRoutes.Ticket, Handle);
    }

    private static async Task<IResult> Handle(
        Guid id,
        IReservationService reservationService,
        CancellationToken ct)
    {
        var result = await reservationService.GetInvoiceByReservationIdAsync(id, ct);
        if (!result.IsSuccess) return result.ToProblem();

        var inv = result.Value!;
        return Results.Ok(new TicketResponse
        {
            TicketCode = inv.TicketCode ?? string.Empty,
            InvoiceNumber = inv.InvoiceNumber,
            ReservationId = inv.ReservationId,
            Seats = inv.Seats,
            TotalAmount = inv.TotalAmount,
            PaymentProvider = inv.PaymentProvider,
            ContactInfo = inv.ContactInfo,
            PaidAt = inv.PaidAt
        });
    }
}
