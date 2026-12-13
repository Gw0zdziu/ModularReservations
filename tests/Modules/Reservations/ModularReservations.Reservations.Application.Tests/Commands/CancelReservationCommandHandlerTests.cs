using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.CancelReservation;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class CancelReservationCommandHandlerTests
{
    private readonly FakeTimeProvider _fakeTimeProvider;
    public CancelReservationCommandHandlerTests()
    {
        _fakeTimeProvider = new FakeTimeProvider();
    }

    [Fact]
    public async Task HandleAsync_NotFoundReservation_ThrowsReservationNotFoundException()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();

        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Reservation?)null);
        var cancelReservationRepository = new CancelReservationCommandHandler(mockReservationRepository.Object,
            mockScreeningRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object);
        var reservationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var command = new CancelReservationCommand(reservationId, userId);
        var result = async () => await cancelReservationRepository.HandleAsync(command, It.IsAny<CancellationToken>());
        var exception = await Assert.ThrowsAsync<ReservationNotFoundException>(result);
        Assert.Equal($"Reservation {reservationId} not found", exception.Message);

    }

    [Fact]
    public async Task HandleAsync_NotFoundScreening_ThrowsScreeningNotFoundException()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var reservationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var screeningId = Guid.NewGuid();
        var now = DateTime.UtcNow;
        var reservationDate = DateTime.UtcNow.AddMinutes(-10);
        var seatId = Guid.NewGuid();
        var reservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(reservation);
        mockScreeningRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Screening?)null);
        var cancelReservationRepository = new CancelReservationCommandHandler(mockReservationRepository.Object,
            mockScreeningRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object);
        var command = new CancelReservationCommand(reservationId, userId);
        var result = async () => await cancelReservationRepository.HandleAsync(command, It.IsAny<CancellationToken>());
        var exception = await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
        Assert.Equal($"Screening {screeningId} not found", exception.Message);
    }

    [Fact]
    public async Task HandleAsync_ValidDate_CallCommitAsync()
    {
        var mockReservationRepository = new Mock<IReservationRepository>();
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        var movieId = Guid.NewGuid();
        var screeningDate = DateTime.UtcNow.AddDays(1);
        var now = DateTime.UtcNow;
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
        var reservation = Reservation.Create(reservationId, now, screeningId, reservationDate, seatId, userId);
        reservation.ConfirmReservation();
        mockUnitOfWork.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>()));
        mockReservationRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(reservation);
        mockReservationRepository.Setup(x => x.Update(It.IsAny<Reservation>()));
        mockScreeningRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(screening);
        var cancelReservationRepository = new CancelReservationCommandHandler(mockReservationRepository.Object,
            mockScreeningRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object);
        var command = new CancelReservationCommand(reservationId, userId);
        await cancelReservationRepository.HandleAsync(command, It.IsAny<CancellationToken>());
        mockReservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);

    }
}
