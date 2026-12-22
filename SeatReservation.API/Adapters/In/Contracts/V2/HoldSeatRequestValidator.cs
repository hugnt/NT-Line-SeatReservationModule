using FluentValidation;

namespace SeatReservation.API.Adapters.In.Contracts.V2;

public sealed class HoldSeatRequestValidator : AbstractValidator<HoldSeatRequest>
{
    public HoldSeatRequestValidator()
    {
        RuleFor(x => x.SeatIds)
            .NotEmpty().WithMessage("Phải chọn ít nhất 1 ghế.")
            .Must(s => s.Count <= 8).WithMessage("Tối đa 8 ghế mỗi lần đặt.")
            .Must(ValidateSweetboxPairs).WithMessage("Ghế đôi hàng I (Sweetbox) phải chọn theo cặp (I1-I2, I3-I4, I5-I6, I7-I8).");

        RuleForEach(x => x.SeatIds)
            .Matches("^[A-Ia-i][1-8]$").WithMessage("Mã ghế '{PropertyValue}' phải nằm trong khoảng A1–I8.");
    }

    private static bool ValidateSweetboxPairs(List<string> seatIds)
    {
        var cols = seatIds
            .Select(s => s.Trim().ToUpperInvariant())
            .Where(s => s.Length == 2 && s[0] == 'I' && char.IsDigit(s[1]))
            .Select(s => s[1] - '0')
            .ToHashSet();

        return cols.Count == 0 || (cols.Count % 2 == 0 && cols.All(c => cols.Contains(c % 2 == 1 ? c + 1 : c - 1)));
    }
}