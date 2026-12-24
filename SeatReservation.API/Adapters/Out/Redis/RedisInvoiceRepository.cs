using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Ports.Out;
using StackExchange.Redis;
using System.Text.Json;

namespace SeatReservation.API.Adapters.Out.Redis;

public sealed class RedisInvoiceRepository(IConnectionMultiplexer redis) : IInvoiceRepository
{
    private readonly IDatabase _db = redis.GetDatabase();
    private static string InvoiceKey(Guid id) => $"cinema:invoice:{id:N}";
    private static string ByReservationKey(Guid reservationId) => $"cinema:invoice:by-res:{reservationId:N}";

    public async Task SaveAsync(Invoice invoice, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(invoice);
        await _db.StringSetAsync(InvoiceKey(invoice.Id), json);
        await _db.StringSetAsync(ByReservationKey(invoice.ReservationId), invoice.Id.ToString("N"));
    }

    public async Task<Invoice?> GetByReservationIdAsync(Guid reservationId, CancellationToken ct = default)
    {
        var idRaw = await _db.StringGetAsync(ByReservationKey(reservationId));
        if (idRaw.IsNullOrEmpty || !Guid.TryParse(idRaw.ToString(), out var invoiceId))
            return null;

        var json = await _db.StringGetAsync(InvoiceKey(invoiceId));
        return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize<Invoice>(json.ToString());
    }
}