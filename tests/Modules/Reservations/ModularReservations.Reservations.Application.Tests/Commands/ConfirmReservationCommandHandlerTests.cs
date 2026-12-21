using ModularReservations.Reservations.Application.Commands.ConfirmReservation;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class ConfirmReservationCommandHandlerTests
{
    public ConfirmReservationCommandHandlerTests()
    {

    }

    [Fact]
    public async Task HandleAsync_NotFoundReservation_ThrowsReservationNotFoundException()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reservation?)null);
        var confirmReservationCommandHandler = new ConfirmReservationCommandHandler(mockReservationRepository.Object, mockUnitOfWork.Object);
        var confirmReservationCommand = new ConfirmReservationCommand(reservationId);
        var result = async () => await confirmReservationCommandHandler.HandleAsync(confirmReservationCommand, CancellationToken.None);
        await Assert.ThrowsAsync<ReservationNotFoundException>(result);
    }

    [Fact]
    public async Task HandleAsync_PendingReservation_UpdatesAndCallsCommitAsync()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow.AddMinutes(-5);
        var screeningId = Guid.NewGuid();
        var reservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        var confirmReservationCommandHandler = new ConfirmReservationCommandHandler(mockReservationRepository.Object, mockUnitOfWork.Object);
        var confirmReservationCommand = new ConfirmReservationCommand(reservationId);
        await confirmReservationCommandHandler.HandleAsync(confirmReservationCommand, CancellationToken.None);
        mockReservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
