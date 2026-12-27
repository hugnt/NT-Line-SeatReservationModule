using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeatReservation.API.Core.Models;
using SeatReservation.API.Core.Models.Entity;

namespace SeatReservation.API.Adapters.Out.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable(PersistenceConstants.Tables.Invoices);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.InvoiceNumber)
            .HasMaxLength(64)
            .IsRequired();

        builder.HasIndex(x => x.InvoiceNumber)
            .IsUnique();

        builder.HasIndex(x => x.ReservationId)
            .IsUnique();

        builder.Property(x => x.GuestId)
            .HasMaxLength(128);

        builder.Property(x => x.TotalAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.PaymentProvider)
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(x => x.ContactInfo)
            .HasMaxLength(256);

        builder.Property(x => x.TicketCode)
            .HasMaxLength(32);

        builder.OwnsMany(x => x.Seats, seat =>
        {
            seat.ToTable(PersistenceConstants.Tables.InvoiceSeats);
            seat.WithOwner().HasForeignKey(PersistenceConstants.Columns.InvoiceId);

            seat.Property(s => s.Id)
                .HasColumnName(PersistenceConstants.Columns.SeatId)
                .HasMaxLength(16)
                .IsRequired();

            seat.HasKey(PersistenceConstants.Columns.InvoiceId, nameof(ReservationSeatItem.Id));

            seat.Property(s => s.Tier)
                .HasConversion<string>()
                .HasMaxLength(32);

            seat.Property(s => s.UnitPrice)
                .HasPrecision(18, 2);
        });
    }
}
