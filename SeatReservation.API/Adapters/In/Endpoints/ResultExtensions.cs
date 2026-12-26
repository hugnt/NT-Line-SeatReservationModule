using SeatReservation.API.Core.Common;

namespace SeatReservation.API.Adapters.In.Endpoints;

public static class ResultExtensions
{
    public static IResult ToProblem(this Result result)
    {
        var error = result.Error!;
        var detail = string.Join("; ", result.Errors.Select(e => e.Message));

        var statusCode = error.Type switch
        {
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Code,
            detail: detail);
    }
}
