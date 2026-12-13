using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.ExpireReservation;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class ExpireReservationCommandHandlerTests
{
    private readonly FakeTimeProvider _fakeTimeProvider;

    public ExpireReservationCommandHandlerTests()
    {
        _fakeTimeProvider = new FakeTimeProvider();
    }

    [Fact]
    public async Task HandleAsync_ReservationIsNull_ThrowsReservationNotFoundException()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reservation?)null);
        var expireReservationCommand = new ExpireReservationCommand(reservationId);
        var expireReservationCommandHandler =
            new ExpireReservationCommandHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object);
        var result = async () =>
            await expireReservationCommandHandler.HandleAsync(expireReservationCommand, CancellationToken.None);
        await Assert.ThrowsAsync<ReservationNotFoundException>(result);
    }

    [Fact]
    public async Task HandleAsync_CallCommitAsyncAndUpdate()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var screeningId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow.AddMinutes(-5);
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _fakeTimeProvider.SetUtcNow(DateTimeOffset.UtcNow.AddMinutes(20));
        var reservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        var expireReservationCommand = new ExpireReservationCommand(reservationId);
        var expireReservationCommandHandler =
            new ExpireReservationCommandHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object);
        await expireReservationCommandHandler.HandleAsync(expireReservationCommand, CancellationToken.None);
        mockReservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

    }
}
