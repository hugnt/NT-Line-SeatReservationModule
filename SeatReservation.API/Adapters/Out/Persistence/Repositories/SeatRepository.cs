using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;
using SeatReservation.API.Core.Ports.Out;

namespace SeatReservation.API.Adapters.Out.Persistence.Repositories;

public sealed class SeatRepository(SeatReservationDbContext dbContext) : ISeatRepository
{
    // Ensures atomic check-and-lock semantics when running against the InMemory provider.
    // Relational providers additionally use a database transaction.
    private static readonly SemaphoreSlim LockGate = new(1, 1);

    public Task<List<SeatLayout>> GetSeatLayoutAsync(CancellationToken ct = default)
        => dbContext.Seats
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .Select(s => new SeatLayout { Id = s.Id, Tier = s.Tier })
            .ToListAsync(ct);

    public async Task<List<Seat>> GetAllSeatsAsync(CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var seats = await dbContext.Seats
            .AsNoTracking()
            .OrderBy(s => s.Id)
            .ToListAsync(ct);

        foreach (var seat in seats)
        {
            if (IsExpiredLock(seat, now))
            {
                seat.Status = SeatStatus.Available;
                seat.LockedByGuestId = null;
                seat.LockedUntil = null;
            }
        }

        return seats;
    }

    public async Task<bool> TryLockSeatsAsync(
        string guestId,
        List<string> seatIds,
        TimeSpan ttl,
        CancellationToken ct = default)
    {
        await LockGate.WaitAsync(ct);
        try
        {
            await using var transaction = dbContext.Database.IsRelational()
                ? await dbContext.Database.BeginTransactionAsync(ct)
                : null;

            var now = DateTimeOffset.UtcNow;
            var seats = await dbContext.Seats
                .Where(s => seatIds.Contains(s.Id))
                .ToListAsync(ct);

            if (seats.Count != seatIds.Count)
                return false;

            if (seats.Any(s => !IsAvailableForLock(s, now)))
                return false;

            var lockedUntil = now.Add(ttl);
            foreach (var seat in seats)
            {
                seat.Status = SeatStatus.Locked;
                seat.LockedByGuestId = guestId;
                seat.LockedUntil = lockedUntil;
            }

            await dbContext.SaveChangesAsync(ct);

            if (transaction is not null)
                await transaction.CommitAsync(ct);

            return true;
        }
        finally
        {
            LockGate.Release();
        }
    }

    public async Task ConfirmSeatsAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        await LockGate.WaitAsync(ct);
        try
        {
            var seats = await dbContext.Seats
                .Where(s => seatIds.Contains(s.Id))
                .ToListAsync(ct);

            foreach (var seat in seats)
            {
                seat.Status = SeatStatus.Confirmed;
                seat.LockedByGuestId = guestId;
                seat.LockedUntil = null;
            }

            await dbContext.SaveChangesAsync(ct);
        }
        finally
        {
            LockGate.Release();
        }
    }

    public async Task ReleaseLocksAsync(string guestId, List<string> seatIds, CancellationToken ct = default)
    {
        await LockGate.WaitAsync(ct);
        try
        {
            var seats = await dbContext.Seats
                .Where(s => seatIds.Contains(s.Id)
                    && s.Status == SeatStatus.Locked
                    && s.LockedByGuestId == guestId)
                .ToListAsync(ct);

            foreach (var seat in seats)
            {
                seat.Status = SeatStatus.Available;
                seat.LockedByGuestId = null;
                seat.LockedUntil = null;
            }

            await dbContext.SaveChangesAsync(ct);
        }
        finally
        {
            LockGate.Release();
        }
    }

    private static bool IsExpiredLock(Seat seat, DateTimeOffset now)
        => seat.Status == SeatStatus.Locked
            && seat.LockedUntil.HasValue
            && seat.LockedUntil.Value <= now;

    private static bool IsAvailableForLock(Seat seat, DateTimeOffset now)
        => seat.Status == SeatStatus.Available || IsExpiredLock(seat, now);
}
