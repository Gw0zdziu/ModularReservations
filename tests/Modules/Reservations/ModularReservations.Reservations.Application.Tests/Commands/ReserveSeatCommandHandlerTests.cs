using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.ReserveSeat;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Exceptions.Screenings;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class ReserveSeatCommandHandlerTests
{
    private static readonly Guid ReservationId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid MovieId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ScreeningDate = new(2026, 1, 10, 18, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IScreeningRepository> _screeningRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(Now));

    private ReserveSeatCommandHandler NewHandler() =>
        new(_screeningRepository.Object, _timeProvider, _unitOfWork.Object);

    private static ReserveSeatCommand NewCommand(Guid screeningId, Guid seatId) =>
        new(screeningId, seatId, UserId, ReservationId);

    private static Screening NewScreening() =>
        Screening.Create(ScreeningDate, Now, MovieId, new List<SeatPosition> { new(1, 1) });

    [Fact]
    public async Task HandleAsync_ScreeningNotFound_ThrowsScreeningNotFoundException()
    {
        var screeningId = Guid.NewGuid();
        _screeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);

        var result = () => NewHandler().HandleAsync(NewCommand(screeningId, Guid.NewGuid()), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
        Assert.Equal($"Screening {screeningId} not found", exception.Message);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_SeatAlreadyReserved_ThrowsSeatAlreadyReservedException()
    {
        var screening = NewScreening();
        var seat = screening.Seats.First();
        screening.ReserveSeat(seat.Id, Guid.NewGuid(), Now, Guid.NewGuid());
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);

        var result = () => NewHandler().HandleAsync(NewCommand(screening.Id, seat.Id), CancellationToken.None);

        await Assert.ThrowsAsync<SeatAlreadyReservedException>(result);
        _screeningRepository.Verify(x => x.Update(It.IsAny<Screening>()), Times.Never);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_FreeSeat_ReservesSeatUpdatesAndCallsCommitAsync()
    {
        var screening = NewScreening();
        var seat = screening.Seats.First();
        _screeningRepository.Setup(x => x.GetByIdAsync(screening.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);

        await NewHandler().HandleAsync(NewCommand(screening.Id, seat.Id), CancellationToken.None);

        Assert.True(seat.IsReserved);
        _screeningRepository.Verify(x => x.Update(screening), Times.Once);
        _unitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
