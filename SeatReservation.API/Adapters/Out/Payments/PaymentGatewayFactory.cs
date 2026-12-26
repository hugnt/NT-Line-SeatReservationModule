using SeatReservation.API.Core.Common;
using SeatReservation.API.Core.Errors;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Payments;

public sealed class PaymentGatewayFactory(IServiceProvider sp) : IPaymentGatewayFactory
{
    public Result<IPaymentGateway> GetGateway(PaymentProvider provider)
    {
        var gateway = sp.GetKeyedService<IPaymentGateway>(provider);
        return gateway is null
            ? Result.Failure<IPaymentGateway>(DomainErrors.Payment.Unsupported(provider))
            : Result.Success(gateway);
    }
}