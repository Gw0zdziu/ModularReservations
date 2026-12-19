using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Application.IntegrationEvents.PaymentCompleted;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.Statuses;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.IntegrationEvents;

public class PaymentCompletedEventHandlerTests
{
    [Fact]
    public async Task HandleAsync_ReservationIsNull_ThrowsReservationNotFoundException()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var paymentCompletedEvent = new PaymentCompletedEvent(reservationId);


        var paymentCompletedEventHandler =
            new PaymentCompletedEventHandler(mockReservationRepository.Object, mockUnitOfWork.Object);
        var result = async () =>
            await paymentCompletedEventHandler.HandleAsync(paymentCompletedEvent, messageId, CancellationToken.None);
        await Assert.ThrowsAsync<ReservationNotFoundException>(result);
    }

    [Fact]
    public async Task HandleAsync_GetByIdAsyncReturnReservation_ConfirmReservationAndUpdate()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var reservationDate = DateTime.UtcNow;
        var reservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        mockReservationRepository
            .Setup(x => x.GetByIdAsync(reservationId, CancellationToken.None))
            .ReturnsAsync(reservation);
        mockUnitOfWork
            .Setup(x => x.CommitAsync(CancellationToken.None));
        var paymentCompletedEvent = new PaymentCompletedEvent(reservationId);
        var paymentCompletedEventHandler =
            new PaymentCompletedEventHandler(mockReservationRepository.Object, mockUnitOfWork.Object);
        await paymentCompletedEventHandler.HandleAsync(paymentCompletedEvent, messageId, CancellationToken.None);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        mockReservationRepository.Verify(x => x.Update(reservation), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(CancellationToken.None), Times.Once);
    }
}
