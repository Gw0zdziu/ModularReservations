using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Shared.Infrastructure.Converts;

namespace ModularReservations.Payments.Infrastructure.DbContextPayment.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .ValueGeneratedNever();
        builder.Property(p => p.CreatedDate)
            .HasConversion<UtcDateTimeConverter>();
        builder.Property(p => p.PaymentDate)
            .HasConversion<UtcDateTimeConverter>();
        builder.Ignore(x => x.Events);
        builder.Property(p => p.Status)
            .HasMaxLength(15)
            .HasConversion<string>()
            .IsConcurrencyToken();
        builder.Property(p => p.Amount)
            .HasPrecision(18, 2);
        builder.HasIndex(p => p.ReservationId)
            .IsUnique();
        builder.Property(p => p.Currency)
            .HasMaxLength(3);
        builder.Property(p => p.PaymentMethod)
            .HasMaxLength(15);
    }
}
