using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using ModularReservations.Reservations.Application.EventHandlers.ReservationCancelled;
using ModularReservations.Reservations.Application.EventHandlers.SeatReserved;
using ModularReservations.Reservations.Application.Exceptions;
using ModularReservations.Reservations.Domain.Aggregates;
using ModularReservations.Reservations.Domain.Events.Screenings;
using ModularReservations.Reservations.Domain.Interfaces.Repositories;
using ModularReservations.Shared.UnitOfWorks;
using Moq;

namespace ModularReservations.Reservations.Application.Tests.EventHandlers;

public class SeatReservedEventHandlerTests
{
    private readonly FakeTimeProvider _fakeTimeProvider;
    private readonly FakeLogger<SeatReservedEventHandler> _fakeLogger;

    public SeatReservedEventHandlerTests()
    {
        _fakeTimeProvider = new FakeTimeProvider();
    }
    [Fact]
    public async Task HandleAsync_ReservationIsNullAndScreeningIsNuLL_LogErrorReservationNotFound()
    {
        var screeningId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var seatId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var reservationDate = DateTime.UtcNow;
        _fakeTimeProvider.SetUtcNow(DateTimeOffset.UtcNow);
        var now = _fakeTimeProvider.GetUtcNow().UtcDateTime;
        var reservationCanceledEvent = new SeatReservedEvent(screeningId, seatId, userId, reservationDate, reservationId);
        var mockScreeningRepository = new Mock<IScreeningRepository>();
        var mockUnitOfWork = new Mock<IUnitOfWork>();
        var mockReservationRepository = new Mock<IReservationRepository>();

        mockScreeningRepository.Setup(x => x.GetByIdAsync(screeningId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Screening?)null);
        var seatReservedEventHandler =
            new SeatReservedEventHandler(mockReservationRepository.Object, _fakeTimeProvider, mockUnitOfWork.Object,mockScreeningRepository.Object, _fakeLogger);
        await seatReservedEventHandler
            .HandleAsync(reservationCanceledEvent, messageId, CancellationToken.None);

        mockUnitOfWork.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
