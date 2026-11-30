using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ModularReservations.Shared.Infrastructure.Messaging.Inbox;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("InboxMessages");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.Id, x.EventHandlerName })
            .IsUnique();
        builder.Property(x => x.Id)
            .ValueGeneratedNever();
        builder.Property(x => x.EventHandlerName)
            .HasMaxLength(100)
            .IsRequired();
    }
}
