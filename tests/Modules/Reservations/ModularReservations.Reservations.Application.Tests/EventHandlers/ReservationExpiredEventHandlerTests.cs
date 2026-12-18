using ModularReservations.Reservations.Application.EventHandlers.ReservationCancelled;
using ModularReservations.Reservations.Application.EventHandlers.ReservationExpired;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.EventHandlers;

public class ReservationExpiredEventHandlerTests
{
    [Fact]
    public async Task HandleAsync_ScreeningIsNull_ThrowsScreeningNotFoundException()
    {
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var reservationCanceledEvent = new ReservationExpiredEvent(screeningId, seatId, reservationId);
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        mockScreeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);

        var reservationExpiredEventHandler =
            new ReservationExpiredEventHandler(mockScreeningRepository.Object, mockUnitOfWork.Object);
        var result = async () => await reservationExpiredEventHandler
            .HandleAsync(reservationCanceledEvent, messageId, CancellationToken.None);
        await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ScreeningIdExist_CommitChanges()
    {
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var screeningDate = now.AddHours(1);
        var movieId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var seatPositions = new List<SeatPosition>()
        {
            new(1, 1),
            new(1, 2),
            new(2, 1),
            new(2, 2)
        }.AsReadOnly();
        var screening = Screening.Create(screeningDate, now, movieId, seatPositions);
        var seat = screening.Seats.First(x => x.Position is { NumberInRow: 1, RowNumber: 1 });
        screening.ReserveSeat(seat.Id, userId, screeningDate.AddHours(-1), reservationId);
        var reservationCanceledEvent = new ReservationCancelledEvent(screening.Id, seat.Id, reservationId);
        mockScreeningRepository.Setup(x => x.GetByIdAsync(screening.Id, CancellationToken.None))
            .ReturnsAsync(screening);
        mockUnitOfWork.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()));
        var reservationCancelledEventHandler =
            new ReservationCancelledEventHandler(mockScreeningRepository.Object, mockUnitOfWork.Object);
        await reservationCancelledEventHandler
            .HandleAsync(reservationCanceledEvent, messageId, CancellationToken.None);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        mockScreeningRepository.Verify(x => x.Update(screening), Times.Once);
        Assert.False(seat.IsReserved);
    }
}
