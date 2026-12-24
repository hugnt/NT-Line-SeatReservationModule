using SeatReservation.API.Adapters.Out.Data;
using SeatReservation.API.Adapters.Out.Decorators;
using SeatReservation.API.Adapters.Out.Payments;
using SeatReservation.API.Adapters.Out.Redis;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SeatReservation.API.Adapters.Out;

public static class ServiceRegistration
{
    public static IServiceCollection AddOutboundAdapters(this IServiceCollection services)
    {
        services.AddSingleton(new ActivitySource("SeatReservation.Telemetry"));
        services.AddSingleton(new Meter("SeatReservation.Telemetry"));

        // Data & Redis
        services.AddSingleton<CinemaDataLoader>();
        services.AddSingleton<ISeatTypeRepository, JsonSeatTypeRepository>();
        services.AddScoped<ISeatRepository, RedisSeatRepository>();
        services.AddScoped<ISeatCache, RedisSeatCache>();
        services.AddScoped<IReservationHoldCache, RedisReservationHoldCache>();
        services.AddScoped<IInvoiceRepository, RedisInvoiceRepository>();

        // Keyed Services + Factory (Payment Gateways)
        services.AddKeyedScoped<IPaymentGateway, MomoPaymentGateway>(PaymentProvider.Momo);
        services.AddKeyedScoped<IPaymentGateway, VnpayPaymentGateway>(PaymentProvider.Vnpay);
        services.AddKeyedScoped<IPaymentGateway, CashPaymentGateway>(PaymentProvider.Cash);
        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();

        // Scrutor Decorators
        services.Decorate<ISeatService, CachingSeatDecorator>();
        services.Decorate<IReservationService, TelemetryReservationDecorator>();

        return services;
    }
}