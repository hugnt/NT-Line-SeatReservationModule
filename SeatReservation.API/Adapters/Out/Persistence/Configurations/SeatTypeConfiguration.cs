using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Adapters.Out.Persistence.Configurations;

internal sealed class SeatTypeConfiguration : IEntityTypeConfiguration<SeatType>
{
    public void Configure(EntityTypeBuilder<SeatType> builder)
    {
        builder.ToTable(PersistenceConstants.Tables.SeatTypes);

        builder.HasKey(x => x.Tier);

        builder.Property(x => x.Tier)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(x => x.DisplayName)
            .HasMaxLength(100);

        builder.Property(x => x.UnitPrice)
            .HasPrecision(18, 2);
    }
}
