using Microsoft.EntityFrameworkCore;
using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Infrastructure.DbContextPayment.Configurations;

namespace ModularReservations.Payments.Infrastructure.DbContextPayment;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options): base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payments");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
    }
}
