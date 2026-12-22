using System.ComponentModel.DataAnnotations;
using System.Net;

namespace SeatReservation.API.Core.Common;

public class Result
{
    public bool IsSuccess { get; set; }
    public List<Error> Errors { get; set; } = [];
    public Result(bool isSuccess, List<Error> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public static Result Success() => new(true, []);
    public static Result Failure(Error error) => new(false, [error]);
    public static Result Failure(List<Error> errors) => new(false, errors);

    public static Result<TValue> Success<TValue>(TValue body) => new(body, true, []);
    public static Result<TValue> Failure<TValue>(Error error) => new(default, false, [error]);
    public static Result<TValue> Failure<TValue>(List<Error> errors) => new(default, false, errors);
    public static Result<TValue> Failure<TValue>(TValue body, Error error) => new(body, false, [error]);
}

public class Result<TValue> : Result
{
    public TValue? Value { get; }

    public Result(TValue? value, bool isSuccess, List<Error> errors)
        : base(isSuccess, errors)
    {
        Value = value;
    }
}