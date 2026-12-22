using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.CancelReservation;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Exceptions.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.Statuses;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class CancelReservationCommandHandlerTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid SeatId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MovieId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new(2026, 1, 10, 11, 55, 0, DateTimeKind.Utc);
    private static readonly DateTime ScreeningDate = new(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IReservationRepository> _reservationRepository = new();
    private readonly Mock<IScreeningRepository> _screeningRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(Now));

    private CancelReservationCommandHandler NewHandler() =>
        new(_reservationRepository.Object, _screeningRepository.Object, _timeProvider, _unitOfWork.Object);

    private static CancelReservationCommand NewCommand() => new(ReservationId, UserId);

    private static Screening NewScreening() =>
        Screening.Create(ScreeningDate, Now, MovieId, new List<SeatPosition> { new(1, 1) });

    private static Reservation NewConfirmedReservation(Guid screeningId)
    {
        var reservation = Reservation.Create(ReservationId, Now, screeningId, ReservationDate, SeatId, UserId);
        reservation.ConfirmReservation();
        return reservation;
    }

    [Fact]
    public async Task HandleAsync_ReservationNotFound_ThrowsReservationNotFoundException()
    {
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reservation?)null);

        var result = () => NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ReservationNotFoundException>(result);
        Assert.Equal($"Reservation {ReservationId} not found", exception.Message);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ScreeningNotFound_ThrowsScreeningNotFoundException()
    {
        var screeningId = Guid.NewGuid();
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewConfirmedReservation(screeningId));
        _screeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);

        var result = () => NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
        Assert.Equal($"Screening {screeningId} not found", exception.Message);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_CancellationDeadlinePassed_ThrowsCancellationDeadlinePassedException()
    {
        var screening = NewScreening();
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewConfirmedReservation(screening.Id));
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);
        _timeProvider.SetUtcNow(new DateTimeOffset(ScreeningDate.AddMinutes(-10)));

        var result = () => NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<CancellationDeadlinePassedException>(result);
        _reservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ConfirmedReservation_CancelsUpdatesAndCallsCommitAsync()
    {
        var screening = NewScreening();
        var reservation = NewConfirmedReservation(screening.Id);
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);

        await NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        _reservationRepository.Verify(x => x.Update(reservation), Times.Once);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
