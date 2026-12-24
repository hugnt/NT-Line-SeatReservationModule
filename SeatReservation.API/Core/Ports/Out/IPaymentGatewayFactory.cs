using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Core.Ports.Out;

public interface IPaymentGatewayFactory
{
    Result<IPaymentGateway> GetGateway(PaymentProvider provider);
}