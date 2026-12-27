using SeatReservation.API.Adapters.Out.Decorators;
using SeatReservation.API.Adapters.Out.Payments;
using SeatReservation.API.Adapters.Out.Persistence;
using SeatReservation.API.Adapters.Out.Redis;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.In;
using SeatReservation.API.Core.Ports.Out;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace SeatReservation.API.Adapters.Out;

public static class ServiceRegistration
{
    public static IServiceCollection AddOutboundAdapters(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(new ActivitySource(TelemetryConstants.SourceName));
        services.AddSingleton(new Meter(TelemetryConstants.SourceName));

        // Persistence (EF Core: InMemory by default; switchable via Database:Provider)
        services.AddPersistence(configuration);

        // Redis Caches
        services.AddScoped<ISeatCache, RedisSeatCache>();
        services.AddScoped<ISeatTypeCache, RedisSeatTypeCache>();
        services.AddScoped<IReservationHoldCache, RedisReservationHoldCache>();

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