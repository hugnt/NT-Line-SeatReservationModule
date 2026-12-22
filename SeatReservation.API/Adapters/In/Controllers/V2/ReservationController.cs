using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SeatReservation.API.Adapters.In.Contracts.Common;
using SeatReservation.API.Adapters.In.Contracts.V2;
using SeatReservation.API.Adapters.In.Filters;
using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Controllers.V2;

[ApiController]
[ApiVersion(2.0)]
[Route("api/v{version:apiVersion}/reservations")]
public sealed class ReservationController(
    IReservationService reservationService,
    IValidator<HoldSeatRequest> validator) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("hold-seats")]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<IActionResult> HoldSeats(
        [FromHeader(Name = "X-Guest-Id")] string guestId,
        [FromBody] HoldSeatRequest request,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await reservationService.HoldSeatsAsync(guestId, request.SeatIds, ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var hold = result.Value;
        return CreatedAtAction(nameof(GetById), new { version = "2", id = hold.Id }, new ReservationResponse
        {
            ReservationId = hold.Id,
            Seats = hold.Seats,
            Total = new MoneyDto { Amount = hold.TotalAmount },
            Status = "Locked",
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(hold.Id, "v2")
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await reservationService.GetDetailAsync(id, ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var detail = result.Value;
        if (detail.Invoice is { } inv)
        {
            return Ok(new ReservationResponse
            {
                ReservationId = inv.ReservationId,
                Seats = inv.Seats,
                Total = new MoneyDto { Amount = inv.TotalAmount, Currency = inv.Currency },
                Status = "Confirmed",
                InvoiceId = inv.Id,
                InvoiceNumber = inv.InvoiceNumber,
                PaymentProvider = inv.PaymentProvider,
                Links = ReservationLinkBuilder.ForInvoice(id, "v2")
            });
        }

        var hold = detail.Hold!;
        return Ok(new ReservationResponse
        {
            ReservationId = hold.Id,
            Seats = hold.Seats,
            Total = new MoneyDto { Amount = hold.TotalAmount },
            Status = "Locked",
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(id, "v2")
        });
    }

    [HttpPost("{id:guid}/confirm")]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<IActionResult> Confirm(
        Guid id,
        [FromHeader(Name = "X-Guest-Id")] string guestId,
        [FromBody] ConfirmReservationRequest? request,
        CancellationToken ct)
    {
        var result = await reservationService.ConfirmAsync(
            guestId, id, request?.PaymentProvider ?? PaymentProvider.Momo, request?.ContactInfo, ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var inv = result.Value;
        return Ok(new ReservationResponse
        {
            ReservationId = inv.ReservationId,
            Seats = inv.Seats,
            Total = new MoneyDto { Amount = inv.TotalAmount, Currency = inv.Currency },
            Status = "Confirmed",
            InvoiceId = inv.Id,
            InvoiceNumber = inv.InvoiceNumber,
            PaymentProvider = inv.PaymentProvider,
            Links = ReservationLinkBuilder.ForInvoice(id, "v2")
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Release(Guid id, [FromHeader(Name = "X-Guest-Id")] string guestId, CancellationToken ct)
    {
        var result = await reservationService.ReleaseAsync(guestId, id, ct);
        return result.IsFailure ? ToProblem(result.Error!) : NoContent();
    }

    [HttpGet("{id:guid}/ticket")]
    public async Task<IActionResult> GetTicket(Guid id, CancellationToken ct)
    {
        var result = await reservationService.GetInvoiceByReservationIdAsync(id, ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var inv = result.Value;
        return Ok(new TicketResponse
        {
            TicketCode = inv.TicketCode,
            InvoiceNumber = inv.InvoiceNumber,
            ReservationId = inv.ReservationId,
            Seats = inv.Seats,
            Total = new MoneyDto { Amount = inv.TotalAmount, Currency = inv.Currency },
            PaymentProvider = inv.PaymentProvider,
            ContactInfo = inv.ContactInfo,
            PaidAt = inv.PaidAt
        });
    }

    private IActionResult ToProblem(Error error) => error.Type switch
    {
        ErrorType.Conflict => Conflict(new ProblemDetails { Status = 409, Title = error.Code, Detail = error.Message }),
        ErrorType.NotFound => NotFound(new ProblemDetails { Status = 404, Title = error.Code, Detail = error.Message }),
        ErrorType.Forbidden => StatusCode(403, new ProblemDetails { Status = 403, Title = error.Code, Detail = error.Message }),
        _ => BadRequest(new ProblemDetails { Status = 400, Title = error.Code, Detail = error.Message })
    };
}