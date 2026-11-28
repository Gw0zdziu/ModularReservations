using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularReservations.Reservations.Infrastructure.DbContextReservations;
using ModularReservations.Shared.Infrastructure.Messaging;
using ModularReservations.Shared.Infrastructure.Messaging.Outbox;

namespace ModularReservations.Reservations.Infrastructure.Jobs;

public sealed class OutboxProcessorReservationsJob: OutboxProcessor<ReservationsDbContext>
{
    public OutboxProcessorReservationsJob(IServiceScopeFactory serviceScopeFactory, IOptions<EventTypeOptions> eventTypeOptions, TimeProvider timeProvider, ILogger<OutboxProcessor<ReservationsDbContext>> logger) : base(serviceScopeFactory, eventTypeOptions, timeProvider, logger)
    {
    }
}
