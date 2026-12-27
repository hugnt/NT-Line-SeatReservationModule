using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Adapters.Out.Persistence.Configurations;

internal sealed class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.ToTable(PersistenceConstants.Tables.Seats);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(16);

        builder.Property(x => x.Tier)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(x => x.LockedByGuestId)
            .HasMaxLength(128);

        builder.HasOne<SeatType>()
            .WithMany()
            .HasForeignKey(x => x.Tier)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
