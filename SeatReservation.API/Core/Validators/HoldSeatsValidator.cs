using FluentValidation;
using SeatReservation.API.Core.Errors;
using SeatReservation.API.Core.Models;

namespace SeatReservation.API.Core.Validators;

public sealed class HoldSeatsValidator : AbstractValidator<HoldSeatsCommand>
{
    private const int MaxSeatsPerBooking = 8;

    public HoldSeatsValidator()
    {
        RuleFor(x => x.GuestId)
            .NotEmpty().WithMessage(ValidationMessages.GuestIdRequired);

        RuleFor(x => x.SeatIds)
            .NotEmpty().WithMessage(ValidationMessages.SeatIdsRequired)
            .Must(s => s.Count <= MaxSeatsPerBooking).WithMessage(ValidationMessages.MaxSeatsPerBooking)
            .Must(ValidateSweetboxPairs).WithMessage(ValidationMessages.SweetboxMustBePaired);

        RuleForEach(x => x.SeatIds)
            .NotEmpty().WithMessage(ValidationMessages.SeatIdEmpty)
            .Matches("^[A-Ia-i][1-8]$").WithMessage(ValidationMessages.SeatIdOutOfRange);
    }

    private static bool ValidateSweetboxPairs(IReadOnlyList<string> seatIds)
    {
        var cols = seatIds
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant())
            .Where(s => s.Length == 2 && s[0] == 'I' && char.IsDigit(s[1]))
            .Select(s => s[1] - '0')
            .ToHashSet();

        return cols.Count == 0 || (cols.Count % 2 == 0 && cols.All(c => cols.Contains(c % 2 == 1 ? c + 1 : c - 1)));
    }
}
