using ModularReservations.Reservations.Application.EventHandlers.ReservationCancelled;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Reservations;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.EventHandlers;

public class ReservationCancelledEventHandlerTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MovieId = Guid.NewGuid();
    private static readonly Guid MessageId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ReservationDate = new(2026, 1, 10, 11, 55, 0, DateTimeKind.Utc);
    private static readonly DateTime ScreeningDate = new(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IScreeningRepository> _screeningRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private ReservationCancelledEventHandler NewHandler() =>
        new(_screeningRepository.Object, _unitOfWork.Object);

    private static ReservationCancelledEvent NewEvent(Guid screeningId, Guid seatId) =>
        new(screeningId, seatId, ReservationId);

    private static Screening NewScreeningWithReservedSeat()
    {
        var screening = Screening.Create(ScreeningDate, Now, MovieId, new List<SeatPosition> { new(1, 1) });
        screening.ReserveSeat(screening.Seats.First().Id, UserId, ReservationDate, ReservationId);
        return screening;
    }

    [Fact]
    public async Task HandleAsync_ScreeningNotFound_ThrowsScreeningNotFoundException()
    {
        var screeningId = Guid.NewGuid();
        _screeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);

        var result = () => NewHandler().HandleAsync(NewEvent(screeningId, Guid.NewGuid()), MessageId, CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
        Assert.Equal($"Screening {screeningId} not found", exception.Message);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ReservedSeat_ReleasesSeatUpdatesAndCallsCommitAsync()
    {
        var screening = NewScreeningWithReservedSeat();
        var seat = screening.Seats.First();
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);

        await NewHandler().HandleAsync(NewEvent(screening.Id, seat.Id), MessageId, CancellationToken.None);

        Assert.False(seat.IsReserved);
        _screeningRepository.Verify(x => x.Update(screening), Times.Once);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
