using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.Commands.ReserveSeat;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Reservations.Domain.ValueObjects;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.Commands;

public class ReserveSeatCommandHandlerTests
{
    private readonly FakeTimeProvider _fakeTimeProvider;

    public ReserveSeatCommandHandlerTests()
    {
        _fakeTimeProvider = new FakeTimeProvider();
    }
    [Fact]
    public async Task HandleAsync_ScreeningIsNull_ScreeningNotFoundException()
    {
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var screeningId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        mockScreeningRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);
        var reserveSeatCommandHandler =
            new ReserveSeatCommandHandler(mockScreeningRepository.Object,  _fakeTimeProvider,mockUnitOfWork.Object);
        var reserveSeatCommand = new ReserveSeatCommand(screeningId, seatId, userId, reservationId);
        var result = async () =>
            await reserveSeatCommandHandler.HandleAsync(reserveSeatCommand, It.IsAny<CancellationToken>());
        await Assert.ThrowsAsync<ScreeningNotFoundException>(result);
    }

    [Fact]
    public async Task HandleAsync_CallCommitAsyncAndUpdate()
    {
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var screeningId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var screeningDate = DateTime.UtcNow.AddDays(1);
        var now = DateTime.UtcNow;
        var movieId = Guid.NewGuid();
        var seatPositions = new List<SeatPosition>()
        {
            new(1, 1),
            new(1,2),
            new(2,1),
            new(2,2)
        };
        var screening = Screening.Create(screeningDate, now, movieId, seatPositions);
        var seatId = screening.Seats.First(x => x.Position is { RowNumber: 1, NumberInRow: 1 }).Id;
        mockScreeningRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(screening);
        mockScreeningRepository.Setup(x => x.Update(It.IsAny<Screening>())).Verifiable();
        var reserveSeatCommandHandler =
            new ReserveSeatCommandHandler(mockScreeningRepository.Object,  _fakeTimeProvider,mockUnitOfWork.Object);
        var reserveSeatCommand = new ReserveSeatCommand(screeningId, seatId, userId, reservationId);
        await reserveSeatCommandHandler.HandleAsync(reserveSeatCommand, It.IsAny<CancellationToken>());
        mockScreeningRepository.Verify(x => x.Update(It.IsAny<Screening>()), Times.Once);
        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
