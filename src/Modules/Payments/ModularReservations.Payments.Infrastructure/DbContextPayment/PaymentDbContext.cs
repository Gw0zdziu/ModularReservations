using Microsoft.EntityFrameworkCore;
using ModularReservations.Payments.Domain.Aggregates;
using ModularReservations.Payments.Infrastructure.DbContextPayment.Configurations;
using ModularReservations.Shared.Infrastructure.Messaging.Inbox;
using ModularReservations.Shared.Infrastructure.Messaging.Outbox;

namespace ModularReservations.Payments.Infrastructure.DbContextPayment;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options): base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("payments");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
    }
}
