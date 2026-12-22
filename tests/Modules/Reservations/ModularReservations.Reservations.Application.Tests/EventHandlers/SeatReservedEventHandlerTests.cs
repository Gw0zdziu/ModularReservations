using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.EventHandlers.SeatReserved;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.Statuses;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.EventHandlers;

public class SeatReservedEventHandlerTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MovieId = Guid.NewGuid();
    private static readonly Guid MessageId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new(2026, 1, 10, 11, 55, 0, DateTimeKind.Utc);
    private static readonly DateTime ExpiredReservationDate = new(2026, 1, 10, 11, 40, 0, DateTimeKind.Utc);
    private static readonly DateTime ScreeningDate = new(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IReservationRepository> _reservationRepository = new();
    private readonly Mock<IScreeningRepository> _screeningRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(Now));
    private readonly FakeLogger<SeatReservedEventHandler> _logger = new();

    private SeatReservedEventHandler NewHandler() =>
        new(_reservationRepository.Object, _timeProvider, _unitOfWork.Object, _screeningRepository.Object, _logger);

    private static SeatReservedEvent NewEvent(Guid screeningId, Guid seatId, DateTime? reservationDate = null) =>
        new(screeningId, seatId, UserId, reservationDate ?? ReservationDate, ReservationId);

    // A screening whose only seat is already reserved, as it is when SeatReservedEvent is published.
    private static Screening NewScreeningWithReservedSeat(DateTime reservationDate)
    {
        var screening = Screening.Create(ScreeningDate, ExpiredReservationDate, MovieId, new List<SeatPosition> { new(1, 1) });
        screening.ReserveSeat(screening.Seats.First().Id, UserId, reservationDate, ReservationId);
        return screening;
    }

    [Fact]
    public async Task HandleAsync_ValidEvent_AddsReservationAndCallsCommitAsync()
    {
        var @event = NewEvent(Guid.NewGuid(), Guid.NewGuid());

        await NewHandler().HandleAsync(@event, MessageId, CancellationToken.None);

        _reservationRepository.Verify(x => x.AddAsync(
            It.Is<Reservation>(r => r.Id == ReservationId && r.Status == ReservationStatus.Pending),
            It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(_logger.Collector.GetSnapshot());
    }

    [Fact]
    public async Task HandleAsync_ReservationCannotBeCreated_ReleasesSeatLogsWarningAndCallsCommitAsync()
    {
        var screening = NewScreeningWithReservedSeat(ExpiredReservationDate);
        var seat = screening.Seats.First();
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);

        await NewHandler().HandleAsync(NewEvent(screening.Id, seat.Id, ExpiredReservationDate), MessageId, CancellationToken.None);

        Assert.False(seat.IsReserved);
        _reservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        var record = _logger.Collector.GetSnapshot().Single();
        Assert.Equal(LogLevel.Warning, record.Level);
        Assert.Equal(
            $"Reservation {ReservationId} could not be created for user {UserId}. Seat {seat.Id} in screening {screening.Id} was released",
            record.Message);
    }

    [Fact]
    public async Task HandleAsync_ReservationCannotBeCreatedAndScreeningNotFound_LogsErrorAndCallsCommitAsync()
    {
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        _screeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);

        await NewHandler().HandleAsync(NewEvent(screeningId, seatId, ExpiredReservationDate), MessageId, CancellationToken.None);

        _reservationRepository.Verify(x => x.AddAsync(It.IsAny<Reservation>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        var record = _logger.Collector.GetSnapshot().Single();
        Assert.Equal(LogLevel.Error, record.Level);
        Assert.Equal(
            $"Reservation {ReservationId} could not be created for user {UserId} and screening {screeningId} was not found. Seat {seatId} was not released",
            record.Message);
    }
}
