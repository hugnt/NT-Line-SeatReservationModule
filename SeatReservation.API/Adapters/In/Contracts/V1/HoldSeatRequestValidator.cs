using FluentValidation;

namespace SeatReservation.API.Adapters.In.Contracts.V1;

public sealed class HoldSeatRequestValidator : AbstractValidator<HoldSeatRequest>
{
    public HoldSeatRequestValidator()
    {
        RuleFor(x => x.SeatId)
            .NotEmpty().WithMessage("Phải nhập mã ghế.")
            .Matches("^[A-Ha-h][1-8]$").WithMessage("API v1 chỉ hỗ trợ ghế đơn hàng A–H (A1–H8). Dùng v2 để đặt ghế đôi hàng I.");
    }
}