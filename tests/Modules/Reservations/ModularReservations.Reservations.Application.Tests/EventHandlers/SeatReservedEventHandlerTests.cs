using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.EventHandlers.SeatReserved;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.EventHandlers;

public class SeatReservedEventHandlerTests
{
    private readonly FakeLogger<SeatReservedEventHandler> _fakeLogger;
    private readonly FakeTimeProvider _fakeTimeProvider;

    public SeatReservedEventHandlerTests()
    {
        _fakeTimeProvider = new FakeTimeProvider();
        _fakeLogger = new FakeLogger<SeatReservedEventHandler>();
    }

    [Fact]
    public async Task HandleAsync_ReservationThrowsException_ReleaseSeat()
    {
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var movieId = Guid.NewGuid();
        var seatPositions = new List<SeatPosition>
        {
            new(1, 1),
            new(1, 2),
            new(2, 1),
            new(2, 2)
        }.AsReadOnly();
        _fakeTimeProvider.SetUtcNow(DateTimeOffset.UtcNow);
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var screeningDate = now.AddDays(1);
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockReservationRepository = new Mock<IReservationRepository>();
        var screening = Screening.Create(screeningDate, now, movieId, seatPositions);
        var seat = screening.Seats.First(x => x.Position is { NumberInRow: 1, RowNumber: 1 });
        var seatReservedEvent = new SeatReservedEvent(screening.Id, seat.Id, userId, reservationDate, reservationId);
        mockScreeningRepository.Setup(x => x.GetByIdAsync(screening.Id, CancellationToken.None))
            .ReturnsAsync(screening);
        screening.ReserveSeat(seat.Id, userId, reservationDate, reservationId);
        var seatReservedEventHandler =
            new SeatReservedEventHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object,
                mockScreeningRepository.Object, _fakeLogger);
        await seatReservedEventHandler
            .HandleAsync(seatReservedEvent, messageId, CancellationToken.None);
        mockScreeningRepository.Verify(x => x.GetByIdAsync(screening.Id, CancellationToken.None), Times.AtLeastOnce);
        mockUnitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
        var record = _fakeLogger.Collector.GetSnapshot().Single();
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Equal(
            $"Reservation {reservationId} could not be created for user {userId}. Seat {seat.Id} in screening {screening.Id} was released",
            record.Message);
        Assert.False(seat.IsReserved);
    }

    [Fact]
    public async Task HandleAsync_ScreeningIsNull_LogErrorAndCommitAsync()
    {
        var screeningId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var movieId = Guid.NewGuid();
        var seatPositions = new List<SeatPosition>
        {
            new(1, 1),
            new(1, 2),
            new(2, 1),
            new(2, 2)
        }.AsReadOnly();
        _fakeTimeProvider.SetUtcNow(DateTimeOffset.UtcNow);
        var reservationDate = DateTime.UtcNow;
        var now = DateTime.UtcNow;
        var screeningDate = now.AddDays(1);
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockReservationRepository = new Mock<IReservationRepository>();
        var screening = Screening.Create(screeningDate, now, movieId, seatPositions);
        var seat = screening.Seats.First(x => x.Position is { NumberInRow: 1, RowNumber: 1 });
        var seatReservedEvent = new SeatReservedEvent(screening.Id, seat.Id, userId, reservationDate, reservationId);
        mockScreeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);
        screening.ReserveSeat(seat.Id, userId, reservationDate, reservationId);
        var seatReservedEventHandler =
            new SeatReservedEventHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object,
                mockScreeningRepository.Object, _fakeLogger);
        await seatReservedEventHandler
            .HandleAsync(seatReservedEvent, messageId, CancellationToken.None);
        mockScreeningRepository.Verify(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        var record = _fakeLogger.Collector.GetSnapshot().Single();
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal(
            $"Reservation {reservationId} could not be created for user {userId} and screening {screening.Id} was not found. Seat {seat.Id} was not released",
            record.Message);
        Assert.True(seat.IsReserved);
    }

    [Fact]
    public async Task HandleAsync_Successfully_CallsAddAsync()
    {
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var movieId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        _fakeTimeProvider.SetUtcNow(DateTimeOffset.UtcNow);
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockReservationRepository = new Mock<IReservationRepository>();
        var seatReservedEvent = new SeatReservedEvent(screeningId, seatId, userId, reservationDate, reservationId);
        var seatReservedEventHandler =
            new SeatReservedEventHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object,
                mockScreeningRepository.Object, _fakeLogger);
        await seatReservedEventHandler
            .HandleAsync(seatReservedEvent, messageId, CancellationToken.None);
        mockReservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
    }
}
