using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Core.Models.Entity;
using SeatReservation.API.Core.Models.Enums;

namespace SeatReservation.API.Adapters.Out.Persistence;

internal static class SeatReservationDbSeeder
{
    public static async Task SeedAsync(SeatReservationDbContext dbContext, CancellationToken ct = default)
    {
        if (!await dbContext.SeatTypes.AnyAsync(ct))
        {
            dbContext.SeatTypes.AddRange(CreateSeatTypes());
            await dbContext.SaveChangesAsync(ct);
        }

        if (!await dbContext.Seats.AnyAsync(ct))
        {
            dbContext.Seats.AddRange(CreateSeats());
            await dbContext.SaveChangesAsync(ct);
        }
    }

    private static List<SeatType> CreateSeatTypes() =>
    [
        new() { Tier = SeatTier.Standard, DisplayName = "Ghế Thường", UnitPrice = 65_000m },
        new() { Tier = SeatTier.Vip, DisplayName = "Ghế VIP", UnitPrice = 85_000m },
        new() { Tier = SeatTier.Sweetbox, DisplayName = "Ghế Đôi Sweetbox", UnitPrice = 90_000m }
    ];

    private static List<Seat> CreateSeats()
    {
        var rows = new (string Row, SeatTier Tier)[]
        {
            ("A", SeatTier.Standard),
            ("B", SeatTier.Standard),
            ("C", SeatTier.Standard),
            ("D", SeatTier.Vip),
            ("E", SeatTier.Vip),
            ("F", SeatTier.Vip),
            ("G", SeatTier.Vip),
            ("H", SeatTier.Vip),
            ("I", SeatTier.Sweetbox)
        };

        var seats = new List<Seat>(rows.Length * 8);
        foreach (var (row, tier) in rows)
        {
            for (var number = 1; number <= 8; number++)
            {
                seats.Add(new Seat
                {
                    Id = $"{row}{number}",
                    Tier = tier,
                    Status = SeatStatus.Available
                });
            }
        }

        return seats;
    }
}
