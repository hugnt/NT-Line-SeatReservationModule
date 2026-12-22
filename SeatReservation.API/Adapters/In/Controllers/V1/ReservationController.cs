using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SeatReservation.API.Adapters.In.Contracts.Common;
using SeatReservation.API.Adapters.In.Contracts.V1;
using SeatReservation.API.Adapters.In.Filters;
using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;

namespace SeatReservation.API.Adapters.In.Controllers.V1;

[ApiController]
[ApiVersion(1.0, Deprecated = true)]
[Route("api/v{version:apiVersion}/reservations")]
public sealed class ReservationController(
    IReservationService reservationService,
    IValidator<HoldSeatRequest> validator) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("hold-seats")]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<IActionResult> HoldSeat(
        [FromHeader(Name = "X-Guest-Id")] string guestId,
        [FromBody] HoldSeatRequest request,
        CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);
        var result = await reservationService.HoldSeatsAsync(guestId, [request.SeatId], ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var hold = result.Value;
        return CreatedAtAction(nameof(GetById), new { version = "1", id = hold.Id }, new ReservationResponse
        {
            ReservationId = hold.Id,
            SeatId = hold.Seats[0].SeatId,
            TotalPrice = hold.TotalAmount,
            Status = "Locked",
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(hold.Id, "v1")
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
                SeatId = inv.Seats[0].SeatId,
                TotalPrice = inv.TotalAmount,
                Status = "Confirmed",
                InvoiceNumber = inv.InvoiceNumber,
                Links = ReservationLinkBuilder.ForInvoice(id, "v1")
            });
        }

        var hold = detail.Hold!;
        return Ok(new ReservationResponse
        {
            ReservationId = hold.Id,
            SeatId = hold.Seats[0].SeatId,
            TotalPrice = hold.TotalAmount,
            Status = "Locked",
            ExpiresAt = hold.ExpiresAt,
            Links = ReservationLinkBuilder.ForHold(id, "v1")
        });
    }

    [HttpPost("{id:guid}/confirm")]
    [ServiceFilter(typeof(IdempotencyFilter))]
    public async Task<IActionResult> Confirm(Guid id, [FromHeader(Name = "X-Guest-Id")] string guestId, CancellationToken ct)
    {
        var result = await reservationService.ConfirmAsync(guestId, id, PaymentProvider.Cash, null, ct);
        if (result.IsFailure) return ToProblem(result.Error!);

        var inv = result.Value;
        return Ok(new ReservationResponse
        {
            ReservationId = inv.ReservationId,
            SeatId = inv.Seats[0].SeatId,
            TotalPrice = inv.TotalAmount,
            Status = "Confirmed",
            InvoiceNumber = inv.InvoiceNumber,
            Links = ReservationLinkBuilder.ForInvoice(id, "v1")
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Release(Guid id, [FromHeader(Name = "X-Guest-Id")] string guestId, CancellationToken ct)
    {
        var result = await reservationService.ReleaseAsync(guestId, id, ct);
        return result.IsFailure ? ToProblem(result.Error!) : NoContent();
    }

    private IActionResult ToProblem(Error error) => error.Type switch
    {
        ErrorType.Conflict => Conflict(new ProblemDetails { Status = 409, Title = error.Code, Detail = error.Message }),
        ErrorType.NotFound => NotFound(new ProblemDetails { Status = 404, Title = error.Code, Detail = error.Message }),
        ErrorType.Forbidden => StatusCode(403, new ProblemDetails { Status = 403, Title = error.Code, Detail = error.Message }),
        _ => BadRequest(new ProblemDetails { Status = 400, Title = error.Code, Detail = error.Message })
    };
}