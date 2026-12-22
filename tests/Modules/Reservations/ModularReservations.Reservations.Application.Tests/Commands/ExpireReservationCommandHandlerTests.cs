using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.ExpireReservation;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Exceptions.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.Statuses;
using ModularReservations.Shared.UnitOfWorks;
using ModularReservations.Reservations.Application.Tests.Helpers;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class ExpireReservationCommandHandlerTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid ScreeningId = Guid.NewGuid();
    private static readonly Guid SeatId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new(2026, 1, 10, 11, 55, 0, DateTimeKind.Utc);
    private static readonly DateTime AfterExpiration = new(2026, 1, 10, 12, 20, 0, DateTimeKind.Utc);

    private readonly Mock<IReservationRepository> _reservationRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(Now));

    private ExpireReservationCommandHandler NewHandler() =>
        new(_reservationRepository.Object, _timeProvider, _unitOfWork.Object);

    private static ExpireReservationCommand NewCommand() => new(ReservationId);

    private static Reservation NewPendingReservation() =>
        Reservation.Create(ReservationId, Now, ScreeningId, ReservationDate, SeatId, UserId);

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
    public async Task HandleAsync_ExpirationDateNotReached_ThrowsReservationNotExpiredYetException()
    {
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewPendingReservation());

        var result = () => NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<ReservationNotExpiredYetException>(result);
        _reservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Expired)]
    [InlineData(ReservationStatus.Cancelled)]
    public async Task HandleAsync_ReservationNotPending_ThrowsInvalidReservationStatusException(ReservationStatus status)
    {
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewPendingReservation().WithStatus(status));

        var result = () => NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidReservationStatusException>(result);
        _reservationRepository.Verify(x => x.Update(It.IsAny<Reservation>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PendingReservationAfterExpirationDate_ExpiresUpdatesAndCallsCommitAsync()
    {
        var reservation = NewPendingReservation();
        _reservationRepository.Setup(x => x.GetByIdAsync(ReservationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservation);
        _timeProvider.SetUtcNow(new DateTimeOffset(AfterExpiration));

        await NewHandler().HandleAsync(NewCommand(), CancellationToken.None);

        Assert.Equal(ReservationStatus.Expired, reservation.Status);
        _reservationRepository.Verify(x => x.Update(reservation), Times.Once);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
