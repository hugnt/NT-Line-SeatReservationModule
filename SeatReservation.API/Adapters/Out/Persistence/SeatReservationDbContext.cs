using Microsoft.EntityFrameworkCore;
using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Adapters.Out.Persistence;

public sealed class SeatReservationDbContext(DbContextOptions<SeatReservationDbContext> options)
    : DbContext(options)
{
    public DbSet<SeatType> SeatTypes => Set<SeatType>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SeatReservationDbContext).Assembly);
    }
}
