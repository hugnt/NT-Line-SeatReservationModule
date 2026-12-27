namespace SeatReservation.API.Core.Ports.Out;

public interface ICache<T>
{
    Task<T?> GetAsync(CancellationToken ct = default);
    Task SetAsync(T value, TimeSpan ttl, CancellationToken ct = default);
    Task RemoveAsync(CancellationToken ct = default);
}

public interface ICache<in TKey, TValue>
{
    Task<TValue?> GetAsync(TKey key, CancellationToken ct = default);
    Task SetAsync(TValue value, TimeSpan ttl, CancellationToken ct = default);
    Task RemoveAsync(TKey key, CancellationToken ct = default);
}
