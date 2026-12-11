using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Reservations.Infrastructure.DbContextReservations;
using ModularReservations.Reservations.Infrastructure.Persistence;
using ModularReservations.Shared.Aggregates;
using ModularReservations.Shared.Infrastructure.Messaging;
using ModularReservations.Shared.Infrastructure.Messaging.Outbox;

namespace ModularReservations.Reservations.Infrastructure.Tests.UnitOfWorks;

public class UnitOfWorkTests
{
    private readonly DbContextOptions<ReservationsDbContext> _dbContextOptions;
    private readonly FakeTimeProvider _fakeTimeProvider;
    private readonly IOptions<EventTypeOptions> _options;
    private readonly string _messageType;

    public UnitOfWorkTests()
    {
        _messageType = "seat_reserved_event";
        _dbContextOptions = new DbContextOptionsBuilder<ReservationsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _fakeTimeProvider = new FakeTimeProvider();
        var eventTypeOptions = new EventTypeOptions();
        eventTypeOptions.Register<SeatReservedEvent>(_messageType);
        _options = Options.Create(eventTypeOptions);
    }

    [Fact]
    public async Task CommitAsync_ValidData_SaveChanges()
    {
        await using var context = new ReservationsDbContext(_dbContextOptions);
        var screeningDate = DateTime.UtcNow.AddDays(1);
        var now = DateTime.UtcNow;
        var reservationDate = DateTime.UtcNow.AddHours(1);
        var movieId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var seatPositions = new List<SeatPosition>()
        {
            new(1, 1),
            new(1,2),
            new(2,1),
            new(2,2)
        };
        var screening = Screening.Create(screeningDate, now, movieId, seatPositions);
        var seatId = screening.Seats.First().Id;
        screening.ReserveSeat(seatId, userId, reservationDate, reservationId);
        context.Entry(screening).State = EntityState.Added;
        var unitOfWork = new UnitOfWork(context, _fakeTimeProvider, _options);
        var cancellationToken = CancellationToken.None;
        await unitOfWork.CommitAsync(cancellationToken);
        var outboxMessages = await context.OutboxMessages.ToListAsync(cancellationToken: cancellationToken);
        var outboxMessage = outboxMessages.First(x => x.Type == _messageType);
        Assert.Single(outboxMessages);
        Assert.Equal(_messageType, outboxMessage.Type);


    }

}
